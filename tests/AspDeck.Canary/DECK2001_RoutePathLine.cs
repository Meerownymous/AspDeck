using AspDeck.Route;

public static class Teas
{
    public static Get All() =>
        new(
            "/teas",
            () => "Green tea"
        );
}
