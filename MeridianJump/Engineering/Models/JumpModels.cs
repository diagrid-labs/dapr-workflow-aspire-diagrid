namespace Engineering.Models;

public record JumpOrder(string Destination, string Stardate);

public record JumpResult(string Destination, string Stardate, string Course, string Status);

public record JumpAuthorization(string Officer, string Stardate, bool Approved);

// Own result type for the authorised jump: Outcome says approved, refused or timed out.
public record AuthorizedJumpResult(string Destination, string Stardate, string Course, string Outcome, string Detail);

public record SubsystemReport(string Subsystem, bool Ready, string Detail);
