namespace Navigation.Activities;

// Must match Engineering.Models.JumpOrder. The two types are matched only by JSON property name,
// so if they drift apart the activity receives nulls without any error.
public record JumpOrder(string Destination, string Stardate);
