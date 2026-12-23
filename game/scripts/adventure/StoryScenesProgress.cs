namespace Adventure;

public sealed partial class Journey
{
    public sealed record StoryScene(string Title, string Speaker, string Line, string First = "", string Second = "");
    public bool SecondAnswer(int page) => page switch { 0 => ChosePower, 2 => ChosePatrol, _ => false };

    // Pages are zero-based and always replay with the answers from this journey.
    public StoryScene SceneAt(int page)
    {
        string First(string paper, string power) => ChosePower ? power : paper;
        string Last(string seal, string patrol) => ChosePatrol ? patrol : seal;
        return Route switch
        {
            1 => new StoryScene(page switch
            {
                0 => "An empty seat", 1 => "Rain on steel", 2 => "The roll call", 3 => "Ink under the door", _ => "Present"
            }, "Bellflower   /   Voice in the blade", page switch
            {
                0 => "Seven names on the Academy roll. Count the shadows in the ink. Six shadows, seven wet footprints. The smallest one asked me to find her name before the last bell. Where shall we listen?",
                1 => First("Aya used a page from an old school register to fold a crane. I can hear a pencil moving in its wings.",
                    SpiritBond>0 ? "You caught my stroke at the lake. The note it left behind is coming from the old bell." :
                    "Meet me by the lake inside your blade. When you catch my stroke, listen to the note it leaves behind.") +
                    " The girl on the far bank keeps tracing a single letter through the rain.",
                2 => First("Under the paper wing you found her handwriting.", "You guarded my blade and heard her whisper.") +
                    " Miki. The Tollkeeper called her name every day for years. The Warden has orders to burn the rest of her class register tonight.",
                3 => Last("Ren pressed the recovered seal into the archive door. The ink ran down the steps in thirty little streams.",
                    "Your patrol kept the rift open long enough to pull the ledger through. Ena let go when she saw a child's drawing inside.") +
                    " Shino wrote a second list. Every child who answered the Choir vanished from the first.",
                _ => "I called each name as the Choir broke. Miki stayed to take attendance. Then she turned the book around. " +
                    Last("Your name is there under ‘visitor’, stamped in red.", "She drew your patrol badge in the margin.") +
                    " She wants to know if you’ll come back for sports day."
            }, page switch { 0 => "Search her school papers.", 2 => "Get Ren inside the archive.", _ => "" },
               page switch { 0 => "Teach me to hear my sword.", 2 => "Take the register through the rift.", _ => "" }),

            2 => new StoryScene(page switch
            {
                0 => "A knot in the sky", 1 => "The false north", 2 => "A map of breath", 3 => "Loose ends", _ => "One star missing"
            }, "Iori   /   Quincy surveyor", page switch
            {
                0 => "See the thread above the school? I tied that knot when my father went missing. Last night it pulled tight enough to cut my thumb. Someone is still holding the other end.",
                1 => First("Aya folded my father’s last survey into a crane. She thought it was scrap paper. Bring it back before it rains.",
                    "Try writing another letter with the bow. Father hid a second compass inside his Schrift, just in case north ever moved.") +
                    " Every needle in this town points straight down.",
                2 => First("Hold the crane against a lamp. Each pinhole is a roof.", "Your new letter lit up the threads under the roofs.") +
                    " The Tollkeeper had been tying the living to the dead. Free one knot by force and a whole street loses its way home. We need the first survey.",
                3 => Last("Ren found the survey in the hollow handle of his seal.", "Ena fired the survey through the closing rift on the tip of an arrow.") +
                    " Father drew this map on his last night. One line leads to the Choir. In the margin he wrote, ‘Leave my knot until last.’",
                _ => "Look up. One dark spot where his thread used to be. We got every family home before I cut that last knot. " +
                    Last("Ren wants an official name for the new constellation.", "Your patrol has taken to calling that dark spot the Archer.") +
                    " I think Father would have liked that."
            }, page switch { 0 => "Find his old survey.", 2 => "Ask Ren for the official chart.", _ => "" },
               page switch { 0 => "Read his signal through my bow.", 2 => "Send a patrol to intercept the chart.", _ => "" }),

            3 => new StoryScene(page switch
            {
                0 => "Half a meal", 1 => "Teeth marks", 2 => "The small ones", 3 => "A hundred mouths", _ => "An extra place"
            }, "Maw   /   Voice in the mask", page switch
            {
                0 => "Wait! Leave a bite for me. You used to hunt beside my shadow. Every time we caught something, you kept half for somebody else. Do you remember who?",
                1 => First("There’s rice on the beak of Aya’s lost crane. Follow that smell. It used to cling to your sleeves.",
                    "Listen when you become Gillian. All those mouths know an old counting rhyme. Yours is the missing verse.") +
                    " Four little paws. Five little paws. Who eats last?",
                2 => First("That crane was a lunch wrapper. Six tiny names inside.", "You finished the rhyme. Six cubs answered.") +
                    " Our pack. The Tollkeeper sold them to Shino for six turns of the bell. The Warden keeps them in separate cages so they can’t sing together.",
                3 => Last("Ren’s seal opened the cages. Five cubs climbed out and one little mask rolled across the floor.",
                    "Your pack carried five cubs through the rift. The sixth came through as a mask between Ena’s teeth.") +
                    " Count again. I’m the sixth. I’ve been calling you from the Choir all this time.",
                _ => "I have paws again. Six bowls in the sand, and you still keep half your supper. " +
                    Last("Ren says hunger doesn’t understand arithmetic.", "The patrol swears someone keeps stealing its spoons.") +
                    " Sit down, big one. This time we saved a place for you."
            }, page switch { 0 => "Follow the scent of our last meal.", 2 => "Find a key for the cages.", _ => "" },
               page switch { 0 => "Let the masks remember.", 2 => "Bring the pack through the rift.", _ => "" }),

            4 => new StoryScene(page switch
            {
                0 => "Two short pulls", 1 => "Lost property", 2 => "The conductor", 3 => "Platform zero", _ => "The long way home"
            }, "Neri   /   Your sister’s voice", page switch
            {
                0 => "Two pulls means I’m safe. Three means come get me. You used to cheat and tug four times just to make me laugh. Can you hear the train behind me? It’s been arriving for years.",
                1 => First("I folded my ticket into a crane and pushed it through a crack in the glass. Aya picked it up by the tracks.",
                    "One of my things still remembers the ride. Carry it until you hear the announcement I heard that night.") +
                    " Please tell me the number on the platform.",
                2 when PlatformAnswered => First("You turned the stub over.", "You sent two short pulses back.") +
                    (Platform == PlatformStage.Safe ? " I saw your light all the way down the carriage." : " I laughed so hard I missed the stop.") +
                    " The Tollkeeper punched my ticket from the passenger side. Now these doors only open for the dead. Can Ren stamp me a return ticket, or can you catch us through a rift?",
                2 => First("A zero under the fold of the ticket.", "A zero in the crackle of the announcement.") +
                    " That’s the platform. The Tollkeeper punched my ticket from the wrong side and now the doors only open for the dead. We need a way off this train.",
                3 => Last("Ren stamped a new ticket. The doors opened just wide enough to slip it through.",
                    "Your patrol raced us through the rift. Ena threw me a rope with a loop at one end.") +
                    " I can see the station under all that sand. When the Choir stops, pull as hard as you can.",
                _ => "My feet hurt. I’d forgotten how good that feels. " +
                    Last("I’m keeping the ticket. I want to show Aya what her little crane did.", "I tied the rope between our wrists so we wouldn’t lose each other in the crowd.") +
                    (Platform switch
                    {
                        PlatformStage.Safe => " You told me you were safe. Now I can write both our names on that lamp.",
                        PlatformStage.Joke => " Go count the marks on the sign. Five. I had years to think of a better joke.",
                        _ => " Give me your hand. One, two, three… four. You still cheat."
                    })
            }, page switch { 0 => "Send me your ticket.", 2 => "I’ll get you a return ticket.", _ => "" },
               page switch { 0 => "I’ll listen through a keepsake.", 2 => "I’ll catch the train from a rift.", _ => "" }),

            5 => new StoryScene(page switch
            {
                0 => "A borrowed name", 1 => "The engraver", 2 => "The second signature", 3 => "A mouth of bone", _ => "In your own hand"
            }, "Vela   /   Mask carver", page switch
            {
                0 => "I carved your name into that bell before you had a human face. I charged one tooth for the work. This morning I found it under my pillow with a note asking for a refund.",
                1 => First("I took a rubbing before the brass cooled. Aya made a bird of it. See if there’s a mark under the wing.",
                    "When you release, let the beast remember its three shapes. Each leaves a different scratch on the inside of the mask.") +
                    " My chisel always skips on the last stroke.",
                2 => First("The rubbing shows two hands at work.", "None of those scratches came from my chisel.") +
                    " Someone signed your name a second time. The Tollkeeper collected a debt from both of you. There’s another soul in the mask.",
                3 => Last("Ren sealed the split down the middle. The other mouth can speak now without using your breath.",
                    "Your patrol pulled the other mask out of the rift. Ena gave it a cloak and a seat by the fire.") +
                    " It asked me to carve a name of its own. First we must break the Choir’s hold on it.",
                _ => "The other one chose ‘Morn’. A difficult word to carve in bone. " +
                    Last("Ren witnessed both signatures and stamped the deed twice.", "Your patrol gave Morn a badge with a blank space for a surname.") +
                    " As for the refund, that tooth is yours. I’ve taken enough."
            }, page switch { 0 => "Show me the original inscription.", 2 => "Let Ren mend the split.", _ => "" },
               page switch { 0 => "I’ll read the scars in my mask.", 2 => "Give the other soul a body.", _ => "" }),
            _ => new StoryScene("", "", "")
        };
    }
}
