using Edison.Client.Network;
using Edison.Common.Models;
using Edison.Common.Network;
using Edison.Common.Protocol;

namespace Edison.Client.Services;

public class VehicleClientService
{
    private readonly TcpClient _client;

    public VehicleClientService(TcpClient client)
    {
        _client = client;
    }

    public async Task<StatusCode> AddAsync(VehicleDto vehicle)
    {
        Message response = await _client.SendAndReceiveAsync(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.AddVehicle,
            Data = VehicleCodec.EncodeAdd(vehicle)
        });

        return ReadStatus(response);
    }

    public async Task<StatusCode> UploadImageAsync(string modelName, string imagePath)
    {
        FileInfo file = new FileInfo(imagePath);

        await _client.SendAsync(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.UploadImage,
            Data = VehicleCodec.EncodeUploadImage(modelName, file.Extension, file.Length)
        });

        await using (FileStream source = new FileStream(imagePath, FileMode.Open, FileAccess.Read, FileShare.Read, FileTransfer.BlockSize, FileOptions.Asynchronous))
        {
            await _client.SendStreamAsync(source, file.Length);
        }

        return ReadStatus(await _client.ReceiveAsync());
    }

    public async Task<StatusCode> UpdateAsync(string modelName, VehicleDto data)
    {
        Message response = await _client.SendAndReceiveAsync(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.UpdateVehicle,
            Data = VehicleCodec.EncodeUpdate(modelName, data)
        });

        return ReadStatus(response);
    }

    public async Task<StatusCode> DeleteAsync(string modelName)
    {
        Message response = await _client.SendAndReceiveAsync(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.DeleteVehicle,
            Data = VehicleCodec.EncodeDelete(modelName)
        });

        return ReadStatus(response);
    }

    public async Task<(StatusCode Status, VehicleCodec.VehicleDetail? Detail)> GetDetailAsync(string modelName)
    {
        Message response = await _client.SendAndReceiveAsync(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.GetVehicle,
            Data = VehicleCodec.EncodeGetVehicleRequest(modelName)
        });

        StringReader sr = new StringReader(response.Data);
        StatusCode status = (StatusCode)FieldDecoder.DecodeInt(sr);
        if (status != StatusCode.Ok)
            return (status, null);

        return (StatusCode.Ok, VehicleCodec.DecodeVehicleDetail(sr));
    }

    public async Task<(StatusCode Status, string? SavedPath)> DownloadImageAsync(string modelName, string destinationFolder)
    {
        await _client.SendAsync(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.DownloadImage,
            Data = VehicleCodec.EncodeGetVehicleRequest(modelName)
        });

        Message response = await _client.ReceiveAsync();
        StringReader sr = new StringReader(response.Data);
        StatusCode status = (StatusCode)FieldDecoder.DecodeInt(sr);
        if (status != StatusCode.Ok)
            return (status, null);

        VehicleCodec.DownloadImageMeta meta = VehicleCodec.DecodeDownloadImageMeta(sr);
        string savePath = Path.Combine(destinationFolder, modelName + meta.Extension);

        await using FileStream dest = new FileStream(savePath, FileMode.Create, FileAccess.Write, FileShare.None, FileTransfer.BlockSize, FileOptions.Asynchronous);
        await _client.ReceiveStreamAsync(dest, meta.SizeInBytes);

        return (StatusCode.Ok, savePath);
    }

    public async Task<(StatusCode Status, IReadOnlyList<VehicleCodec.VehicleDetail> Results)> FilterAsync(VehicleFilter criteria)
    {
        Message response = await _client.SendAndReceiveAsync(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.ListVehicles,
            Data = VehicleCodec.EncodeFilter(criteria)
        });

        StringReader sr = new StringReader(response.Data);
        StatusCode status = (StatusCode)FieldDecoder.DecodeInt(sr);
        if (status != StatusCode.Ok)
            return (status, Array.Empty<VehicleCodec.VehicleDetail>());

        return (StatusCode.Ok, VehicleCodec.DecodeVehicleList(sr));
    }

    private static StatusCode ReadStatus(Message response)
    {
        return (StatusCode)FieldDecoder.DecodeInt(new StringReader(response.Data));
    }
}
