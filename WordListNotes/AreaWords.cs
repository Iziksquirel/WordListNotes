namespace WordListNotes;

// The game's own area words (client 0.1.825a), by word number: "word:servers", servers as bits (1 Δ, 2 Θ, 4 Λ, 8 Σ, 16 Ω).
// An empty word is a number the game doesn't use.
internal static class AreaWords
{
    private const string Raw =
        "Bursting:5|Hidden:3|Expansive:8|Boundless:8|Closed:4|Quiet:4|Plenteous:8|Collapsed:2|Cursed:13|Buried:16|" +
        "Lonely:8|Great:4|Chosen:2|Passed Over:31|Forbidden:3|Haunted:18|Corrupted:4|Oblivious:4|Eternal:4|Smiling:3|" +
        "Momentary:4|Despaired:8|Pagan:9|Silent:2|Distant:16|Hopeless:27|Aqua Field:3|Holy Ground:17|Sea of Sand:16|" +
        "Fort Walls:20|Twin Hills:3|White Devil:8|Hypha:24|Spiral:3|Paradise:12|Fiery Sands:8|Great Seal:16|" +
        "Fertile Land:16|Nothingness:4|Soaring Sky:31|Dolorous:10|Nameless:8|Resurrecting:17|Merciless:2|Dying:8|" +
        "Dazzling:17|Blooming:2|Scattering:16|Pulsating:16|Bounded:3|Evil-eyed:4|Seeker's:4|Confused:10|Grieving:16|" +
        "Madness:8|Sage's:20|Promised:2|Fossil's:4|Worst:8|Widow:6|Prairie:2|Judgment:8|Furnace:16|Haunted Land:8|" +
        "Arctic:4|Walkway:2|Milestone:6|Core:1|Chatting:1|Tested:8|Turbulent:21|Rising:2|Sorrowful:1|Fleeting:4|" +
        "Resonating:8|Snaring:1|Quicksilver:1|Distrusting:16|Implacable:8|Sweltering:8|Fallow:4|False:1|Twins:16|" +
        "Valkyrie:4|Ice Wall:2|Sipping Bug:4|Arena:4|Chaos:4|Grasslands:4|Bigoted:16|Screaming:1|Cruel:2|Splendid:4|" +
        "Dreaming:4|Muted:16|Rotting:2|Graceful:8|Reincarnated:16|Snowflake's:7|Wind Sand's:16|Vindictive:10|Emerald:16|" +
        "Moonlit:18|Starving:8|Countless:3|Tempting:1|Purgatorial:4|Capsule:8|Fate Castle:16|Scars:2|Nobleman:16|" +
        "Gravestone:8|Dry Sea:4|Sacrifice:8|Fallen Angel:11|Altar:11|Discovered:16|Indiscreet:1|Putrid:1|Hideous:1|" +
        "Soft:2|Beautiful:4|Raging:25|Noisy:24|Dog Dancing:8|Rejecting:16|Sleepy:7|Sinking:1|Greedy:2|Voluptuous:4|" +
        "Detestable:2|Chronicling:31|Primitive:16|Gluttonous:2|Hot-blooded:6|Destroyer's:1|Solitary:12|Someone's:27|" +
        "Her:10|Law's:13|Talisman:31|Orange:16|Organ Market:17|Agonizing:1|Geothermal:8|Golden:4|Melody:1|Remnant:12|" +
        "March:2|Giant:16|Touchstone:16|Sunny Demon:8|Messenger:18|Scent:17|New Truth:20|Gate:16|Pilgrimage:1|" +
        "Scaffold:26|Far Thunder:29|Tri Pansy:16|Treasure Gem:1|Stalking:2|Bitter:16|Barking:8|Reckless:5|Perceived:17|" +
        "Generous:20|Obedient:16|Outpouring:8|Capricious:1|Predatory:24|Entwined:2|Abrasive:4|Lightless:10|Shapeless:5|" +
        "Bottomless:16|Guffawing:1|Light Trap:16|Soul:8|Dusk:16|Bemused:4|Astigmatic:1|Fatal:16|Unending:2|Survivor's:8|" +
        "Sacred:4|Miracle:1|His:1|Ghostly:16|Vengeful:8|Fantasy:8|Dead Lands:2|Limit:21|Kaleidoscope:4|Impulse:16|" +
        "Feeling:1|Corridor:4|Drift:4|Cat Market:2|Sanctum:8|Footstep:4|Remains:8|Cabbage:2|Sand Trap:1|Raw Ore:13|" +
        "Mirror World:16|Attracting:8|Spun:16|Lost:3|Incessant:1|Seeding:8|Clean:2|Solemn:4|Unusual:14|Dripping:28|" +
        "Ancient:4|Billowing:2|Jealous:16|Mimic:8|Corroded:16|Cracked:1|Fated:11|Sea of Cloud:10|Morphean:16|Hard Roe:8|" +
        "Prejudiced:9|Loose:5|Lifeless:4|Sun-colored:3|Your:4|Relativistic:22|Half-boiled:2|Festive:2|Gambler's:2|" +
        "Bloody:27|Windmill's:4|Neigh:8|500 Lohan:9|Trajectory:1|Projection:1|Alchemy:3|Crossroad:1|Ringing Ears:9|" +
        "Hog's Run:6|Ebb and Flow:4|Tragedy:5|Ridgeline:2|Clavicle:2|Compass:8|Battlefield:28|Whale:1|Intimidating:8|" +
        "Sickened:2|Plundered:4|Excessive:4|Strayed:8|Vaguely:16|Secretive:1|Sleepless:16|Mysterious:1|Writhing:1|" +
        "Unspeakable:2|Strange:10|Unenduring:4|Breezing:8|Unmatched:3|Imprisoned:1|Disgraced:16|Forest Green:8|Abyss':8|" +
        "Desperate:4|Farewell:2|Mythical:8|Satisfying:12|My:17|Illusionary:8|Bird Grammar:2|Reborn:20|Elusive:16|" +
        "Traveler's:1|Pseudo:2|Fort:16|Stray Bull:1|Excavation:8|Duel:16|Secret Tower:2|Pure Defense:16|Downy Growth:4|" +
        "Safe Haven:28|Lyric Poet:2|Code:10|Treasury:1|Night Grass:10|Crack:1|Frontline:18|Den:4|Passionate:1|Abyss:1|" +
        "Truth's:16|Wavemaster:8|Betrayed:4|Knights:16|Virgin:4|Facing Mirrors:8|Darkside:16|:0|Virtuous:20|Molten:16|" +
        "Sweet:1|Empty:2|Flowing:2|Echoing:4|Thoughtful:8|Comfortable:2|Cherry:16|Melting:4|Unstoppable:1|Healed:2|" +
        "Dark:4|Birthing:8|Routine:4|Tense:16|Excited:1|Referring:5|Frozen:2|:0|Utmost:9|Fancy:4|Unique:16|Muscular:1|" +
        "Dated:2|Refugee's:2|Bygone:20|Baby's:1|Spring:4|Regretful:24|Bestie:18|Beloved:18|Freezing:14|Second:16|" +
        "Supreme:20|Final:17|Sighted:1|In-Law:4|Musing:4|:0|Donation:30|Year:1|Rock Candy:4|Strong Arm:2|Sunburn:8|" +
        "Requiem:1|Moat:16|Touch:2|Twin:1|Makeup:28|Legend:10|Dialogue:2|Forest:4|Comet:2|Greeting:1|Banquet:2|Rival:8|" +
        "Monologue:1|Parade:1";

    private static readonly (string Word, int Servers)[] All = Raw.Split('|')
        .Select(x => { var c = x.LastIndexOf(':'); return (x[..c], int.Parse(x[(c + 1)..])); }).ToArray();

    /// <summary>The area's full name and the servers (bits) where all three words exist; null when a number is not a word.</summary>
    public static (string Name, int Servers)? Find(int a, int b, int c)
    {
        if (!Ok(a) || !Ok(b) || !Ok(c)) return null;
        return ($"{All[a].Word} {All[b].Word} {All[c].Word}", All[a].Servers & All[b].Servers & All[c].Servers);
    }

    private static bool Ok(int i) => i >= 0 && i < All.Length && All[i].Word != "";
}
