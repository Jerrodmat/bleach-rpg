namespace Adventure;

public partial class Studio
{
    bool Creating => CreationRoute > 0;

    void StartingLook()
    {
        string title = form switch {
            0 => "Karakura High",
            1 => "Shin’ō Academy",
            3 => "A young Hollow",
            _ => "Arrancar"
        };
        Text(formButtons,title,2,0,700,56,37,Ink,true);
        string outfit = form switch {
            0 => Style.Female ? "School blazer, red bow and pleated skirt" : "School blazer and trousers",
            1 => Style.Female ? "White kosode and red hakama" : "White kosode and blue hakama",
            3 => "Mask and bone carapace",
            _ => "Glacier coat and mask fragment"
        };
        Text(tabs,outfit,0,0,420,42,16,Gold);
    }

    string CreationHint() => form switch {
        0 => $"You begin as a human. When you awaken as a {Journey.RouteName(CreationRoute)}, you keep your face and build.",
        1 => "You begin as a Soul Reaper cadet in the academy uniform.",
        3 => "You wake up small and hungry in Hueco Mundo. Kill another Hollow to survive.",
        _ => "Your mask has already broken. Discover the name you left behind."
    };
}
