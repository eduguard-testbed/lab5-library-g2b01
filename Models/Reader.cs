namespace Library.Models;

// Represents a registered library reader.
public class Reader
{
    public int CardNumber { get; set; }
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public DateTime RegisteredAt { get; set; }

    public override string ToString()
    {
        return $"Card #{CardNumber}: {FullName} (Phone: {Phone}, Registered: {RegisteredAt:yyyy-MM-dd})";
    }
}
