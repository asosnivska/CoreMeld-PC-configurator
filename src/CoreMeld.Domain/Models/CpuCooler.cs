namespace CoreMeld.Domain.Models;

public class CpuCooler: Component
{
    public int HeightMm { get; set; }
    public int TdpRatingWatts { get; set; }
    public int? FanRpm { get; set; }
    public decimal? NoiseLevelDb { get; set; }
    public int SocketId { get; set; }

    /// <summary>
    /// All supported sockets (cpu_cooler_sockets). Empty means that only SocketId is known.
    /// </summary>
    public IReadOnlyList<int> SocketIds { get; set; } = [];

    public bool SupportsSocket(int socketId)
        => SocketIds.Count > 0 ? SocketIds.Contains(socketId) : SocketId == socketId;
    
}