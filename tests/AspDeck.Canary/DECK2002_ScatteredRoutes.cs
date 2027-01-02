using AspDeck.Route;

public static class Cups
{
    public static JoinedRoute All() =>
        new(
            new Get("/cups", () => "Small"),
            new Get("/cups/large", () => "Large")
        );
}
