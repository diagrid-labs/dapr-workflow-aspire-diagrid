namespace Engineering.Models;

public record JumpOrder(string Destination, string Stardate);

public record JumpResult(string Destination, string Stardate, string Course, string Status);
