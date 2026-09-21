using Edison.Client.Network;
using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Client.Services;

public class VehicleClientService
{
    private readonly TcpClient _client;

    public VehicleClientService(TcpClient client)
    {
        _client = client;
    }

    public StatusCode Add(VehicleDto vehicle)
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.AddVehicle,
            Data = VehicleCodec.EncodeAdd(vehicle)
        });

        return ReadStatus(response);
    }

    public StatusCode UploadImage(string modelName, string imagePath)
    {
        FileInfo file = new FileInfo(imagePath);

        _client.Send(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.UploadImage,
            Data = VehicleCodec.EncodeUploadImage(modelName, file.Extension, file.Length)
        });

        using (FileStream source = file.OpenRead())
        {
            _client.SendStream(source, file.Length);
        }

        return ReadStatus(_client.Receive());
    }

    public StatusCode Update(string modelName, VehicleDto data)
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.UpdateVehicle,
            Data = VehicleCodec.EncodeUpdate(modelName, data)
        });

        return ReadStatus(response);
    }

    public StatusCode Delete(string modelName)
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.DeleteVehicle,
            Data = VehicleCodec.EncodeDelete(modelName)
        });

        return ReadStatus(response);
    }

    public (StatusCode Status, VehicleCodec.VehicleDetail? Detail) GetDetail(string modelName)
    {
        Message response = _client.SendAndReceive(new Message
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

    public (StatusCode Status, string? SavedPath) DownloadImage(string modelName, string destinationFolder)
    {
        _client.Send(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.DownloadImage,
            Data = VehicleCodec.EncodeGetVehicleRequest(modelName)
        });

        Message response = _client.Receive();
        StringReader sr = new StringReader(response.Data);
        StatusCode status = (StatusCode)FieldDecoder.DecodeInt(sr);
        if (status != StatusCode.Ok)
            return (status, null);

        VehicleCodec.DownloadImageMeta meta = VehicleCodec.DecodeDownloadImageMeta(sr);
        string savePath = Path.Combine(destinationFolder, modelName + meta.Extension);

        using FileStream dest = new FileStream(savePath, FileMode.Create, FileAccess.Write);
        _client.ReceiveStream(dest, meta.SizeInBytes);

        return (StatusCode.Ok, savePath);
    }

    public StatusCode Filter(VehicleFilter criteria, out IReadOnlyList<VehicleCodec.VehicleDetail> results)
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.ListVehicles,
            Data = VehicleCodec.EncodeFilter(criteria)
        });

        StringReader sr = new StringReader(response.Data);
        StatusCode status = (StatusCode)FieldDecoder.DecodeInt(sr);
        if (status != StatusCode.Ok)
        {
            results = Array.Empty<VehicleCodec.VehicleDetail>();
            return status;
        }

        results = VehicleCodec.DecodeVehicleList(sr);
        return StatusCode.Ok;
    }

    private static StatusCode ReadStatus(Message response)
    {
        return (StatusCode)FieldDecoder.DecodeInt(new StringReader(response.Data));
    }
}
