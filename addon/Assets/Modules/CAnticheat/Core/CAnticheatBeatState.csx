/// <summary>
/// One player's heartbeat on the host (<see cref="CAnticheatBeatBook"/>): the challenges waiting for an answer (nonce,
/// when sent, when due), the ones that ran out of time (with when they were due) and the ones answered lately (both
/// remembered for a while, to tell a late or repeated answer from a made-up one), per-player sequence counter and the
/// highest sequence number evicted from open/expired, misses in a row, late answers among them, the last round trip and
/// how late the last late answer was.
/// </summary>
public sealed class CAnticheatBeatState
{
	public List<string> Open { get; private set; } = new List<string>();
	public List<double> SentAt { get; private set; } = new List<double>();
	public List<double> DueAt { get; private set; } = new List<double>();
	public List<string> Expired { get; private set; } = new List<string>();
	public List<double> ExpiredAt { get; private set; } = new List<double>();
	public List<string> Answered { get; private set; } = new List<string>();
	public long Number { get; set; }
	public long ForgottenExpired { get; set; }
	public int Misses { get; set; }
	public int Lates { get; set; }
	public double RoundTrip { get; set; } = -1;
	public double LateBy { get; set; }
}
