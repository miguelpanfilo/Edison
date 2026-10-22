using System.Text;
using Edison.Common.Network;
using Edison.Common.Protocol;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Edison.Common.Tests;

[TestClass]
public class AsyncNetworkTests
{
    [DataTestMethod]
    [DataRow("")]
    [DataRow("0004test")]
    [DataRow("Descripción 🚗")]
    public async Task FramesPreserveWireFormatAndFragmentedMessages(string data)
    {
        using var wire = new AsyncOnlyStream();
        var message = new Message { Header = "REQ", Cmd = CommandCode.Login, Data = data };
        await FrameWriter.WriteAsync(wire, message);
        byte[] body = Encoding.UTF8.GetBytes(data);
        byte[] expected = Encoding.ASCII.GetBytes("REQ02")
            .Concat(new[] { (byte)(body.Length >> 8), (byte)body.Length }).Concat(body).ToArray();
        CollectionAssert.AreEqual(expected, wire.ToArray());
        await FrameWriter.WriteAsync(wire, message);
        wire.Position = 0;
        for (int i = 0; i < 2; i++)
        {
            Message result = await FrameReader.ReadAsync(wire);
            Assert.AreEqual(message.Header, result.Header);
            Assert.AreEqual(message.Cmd, result.Cmd);
            Assert.AreEqual(data, result.Data);
            Assert.AreEqual(body.Length, result.DataLength);
        }
        Assert.AreEqual(wire.Length, wire.Position);
    }

    [TestMethod]
    public async Task TruncatedFramesFailInsteadOfWaitingForever()
    {
        byte[] complete = { 82, 69, 81, 48, 50, 0, 2, 65, 66 };
        for (int length = 0; length < complete.Length; length++)
        {
            using var wire = new AsyncOnlyStream(complete[..length]);
            await Assert.ThrowsExceptionAsync<EndOfStreamException>(() => FrameReader.ReadAsync(wire));
        }
    }

    [TestMethod]
    public async Task WriterChecksTwoByteLengthBoundaryBeforeWriting()
    {
        using var wire = new MemoryStream();
        var message = new Message { Header = "REQ", Cmd = CommandCode.Login, Data = new string('a', 65535) };
        await FrameWriter.WriteAsync(wire, message);
        wire.Position = 0;
        Assert.AreEqual(65535, (await FrameReader.ReadAsync(wire)).DataLength);
        wire.SetLength(0);
        message.Data += "a";
        await Assert.ThrowsExceptionAsync<ArgumentException>(() => FrameWriter.WriteAsync(wire, message));
        Assert.AreEqual(0L, wire.Length);
    }

    [TestMethod]
    public async Task TransfersAndDiscardLeaveFollowingFrameUntouched()
    {
        byte[] payload = Enumerable.Range(0, 2500).Select(i => (byte)i).ToArray();
        using var source = new AsyncOnlyStream(payload);
        using var wire = new AsyncOnlyStream();
        await FileTransfer.SendAsync(wire, source, payload.Length);
        await FrameWriter.WriteAsync(wire, new Message { Header = "RES", Cmd = CommandCode.Login, Data = "00" });
        wire.Position = 0;
        using var destination = new AsyncOnlyStream();
        await FileTransfer.ReceiveAsync(wire, destination, payload.Length);
        CollectionAssert.AreEqual(payload, destination.ToArray());
        Assert.AreEqual("00", (await FrameReader.ReadAsync(wire)).Data);
        wire.Position = 0;
        await FileTransfer.DiscardAsync(wire, payload.Length);
        Assert.AreEqual("00", (await FrameReader.ReadAsync(wire)).Data);
    }

    [TestMethod]
    public async Task TransfersRejectTruncationAndNegativeSizes()
    {
        using var source = new AsyncOnlyStream(new byte[] { 1, 2 });
        using var destination = new AsyncOnlyStream();
        await Assert.ThrowsExceptionAsync<EndOfStreamException>(() => FileTransfer.SendAsync(destination, source, 3));
        source.Position = 0;
        await Assert.ThrowsExceptionAsync<EndOfStreamException>(() => FileTransfer.ReceiveAsync(source, destination, 3));
        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => FileTransfer.DiscardAsync(source, -1));
        source.Position = 0;
        await FileTransfer.DiscardAsync(source, 0);
        Assert.AreEqual(0L, source.Position);
    }

    [TestMethod]
    public async Task PendingReadSuspendsAndObservesCancellation()
    {
        using var source = new PendingStream();
        using var cancellation = new CancellationTokenSource();
        Task<Message> read = FrameReader.ReadAsync(source, cancellation.Token);
        Assert.IsFalse(read.IsCompleted);
        cancellation.Cancel();
        await Assert.ThrowsExceptionAsync<TaskCanceledException>(async () => await read.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [TestMethod]
    public async Task PendingWriteAndTransferObserveCancellation()
    {
        using var pending = new PendingStream();
        using var source = new MemoryStream(new byte[] { 1 });
        using var cancellation = new CancellationTokenSource();
        Task write = FrameWriter.WriteAsync(pending, new Message { Header = "REQ", Cmd = CommandCode.Login }, cancellation.Token);
        Task transfer = FileTransfer.SendAsync(pending, source, 1, cancellation.Token);
        Assert.IsFalse(write.IsCompleted);
        Assert.IsFalse(transfer.IsCompleted);
        cancellation.Cancel();
        await Assert.ThrowsExceptionAsync<TaskCanceledException>(async () => await write.WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsExceptionAsync<TaskCanceledException>(async () => await transfer.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    // Solo permite E/S async y fragmenta cada lectura en dos bytes.
    private sealed class AsyncOnlyStream : MemoryStream
    {
        public AsyncOnlyStream() { }
        public AsyncOnlyStream(byte[] bytes) : base(bytes) { }
        public override int Read(byte[] buffer, int offset, int count) => throw new AssertFailedException("Lectura síncrona");
        public override void Write(byte[] buffer, int offset, int count) => throw new AssertFailedException("Escritura síncrona");
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            byte[] bytes = new byte[Math.Min(2, buffer.Length)];
            int read = base.Read(bytes, 0, bytes.Length);
            bytes.AsMemory(0, read).CopyTo(buffer);
            return ValueTask.FromResult(read);
        }
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            byte[] bytes = buffer.ToArray();
            base.Write(bytes, 0, bytes.Length);
            return ValueTask.CompletedTask;
        }
    }

    private sealed class PendingStream : MemoryStream
    {
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return 0;
        }
        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
            => await Task.Delay(Timeout.Infinite, cancellationToken);
    }
}
