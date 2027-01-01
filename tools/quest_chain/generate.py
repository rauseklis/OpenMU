"""Writes the data file of the story chain of Roland the Quest Master.

Tune the numbers here and run "python tools/quest_chain/generate.py" from the repository root. The server installs
the file with StoryChainUpdatePlugIn; a change after the install needs its own update.
"""
import itertools
import json
import textwrap
from pathlib import Path

OUTPUT = Path(__file__).resolve().parents[2] / "src/Persistence/Initialization/Resources/QuestChapters/chain.json"

TEXTS = Path(__file__).resolve().parent / "chain.texts.json"

QUESTS_PER_CHAPTER = 50
CHAIN_GROUP = 102
EVENT_GROUP = 103
LINE_WIDTH = 34  # of the quest window
CHAIN_LENGTH = 1000  # The kill counts rise over the whole chain, also while only a part of it exists.
FIRST_KILLS = 50
LAST_KILLS = 3000

MONSTERS = {
    24: "Worm", 22: "Ice Monster", 23: "Hommerd", 21: "Assassin", 19: "Yeti", 20: "Elite Yeti", 25: "Ice Queen",
    17: "Cyclops", 11: "Ghost", 15: "Skeleton Archer", 5: "Hell Hound", 13: "Hell Spider", 16: "Chief Skeleton Warrior",
    9: "Thunder Lich", 8: "Poison Bull Fighter", 10: "Dark Knight", 18: "Gorgon",
    45: "Bahamut", 46: "Vepar", 47: "Valkyrie", 51: "Great Bahamut", 52: "Silver Valkyrie", 48: "Lizard King",
    36: "Shadow", 39: "Poison Shadow", 34: "Cursed Wizard", 41: "Death Cow", 37: "Devil", 40: "Death Knight",
    35: "Death Gorgon", 49: "Hydra", 38: "Balrog",
    62: "Mutant", 60: "Bloody Wolf", 57: "Iron Wheel", 58: "Tantalos", 61: "Beam Knight", 59: "Zaikan",
    63: "Death Beam Knight",
    69: "Alquamos", 71: "Mega Crust", 70: "Queen Rainier", 73: "Drakan", 74: "Alpha Crust", 72: "Phantom Knight",
    75: "Great Drakan", 77: "Phoenix of Darkness",
    308: "Death Tree", 307: "Forest Orc", 306: "Death Rider", 305: "Blue Golem", 304: "Witch Queen", 309: "Hell Maine",
    # The numbers of Kalima 1; a kill of the same monster in any Kalima counts for them.
    147: "Aegis", 148: "Rogue Centurion", 146: "Blood Soldier", 144: "Death Angel", 149: "Necron",
    145: "Death Centurion", 160: "Schriker", 161: "Illusion of Kundun",
    # Invasion monsters; they roam in from outside, so they belong to no map.
    43: "Golden Budge Dragon", 78: "Golden Goblin", 54: "Golden Soldier", 53: "Golden Titan", 79: "Golden Dragon",
    413: "White Rabbit", 44: "Red Dragon", 135: "White Wizard", 55: "Death King", 1111: "Bone Crusher",
}

MAPS = {
    "Devias": (19, 20, 21, 22, 23, 24, 25),
    "Dungeon": (5, 8, 9, 10, 11, 13, 15, 16, 17, 18),
    "Lost Tower": (34, 35, 36, 37, 38, 39, 40, 41),
    "Atlans": (45, 46, 47, 48, 49, 51, 52),
    "Tarkan": (57, 58, 59, 60, 61, 62, 63),
    "Icarus": (69, 70, 71, 72, 73, 74, 75, 77),
    "Aida": (304, 305, 306, 307, 308, 309),
    "Kalima": (144, 145, 146, 147, 148, 149, 160, 161),
}

EVENT_NAMES = {
    "BloodCastle": "Blood Castle", "DevilSquare": "Devil Square", "ChaosCastle": "Chaos Castle",
    "IllusionTemple": "Illusion Temple",
}
TO_THE_END = {"ChaosCastle": ("Survive", "surviving"), "IllusionTemple": ("Finish", "finishing")}
INVASIONS = {
    43: "Golden Invasion", 78: "Golden Invasion", 54: "Golden Invasion", 53: "Golden Invasion",
    79: "Golden Invasion", 413: "White Rabbit Invasion", 44: "Red Dragon Invasion",
    135: "White Wizard Invasion", 55: "Death King Invasion", 1111: "Dark Skeleton Invasion",
}

# The story lines of each quest type, used in turn.
OFFERS = {
    "hunt": [
        "The roads of {map} are not safe while the {monster} roam. Thin them out.",
        "Travellers from {map} speak of nothing but the {monster}. Deal with them.",
        "A hunter is needed in {map}. The {monster} grow bold.",
        "I can not sleep for the noise from {map}. It is the {monster} again.",
    ],
    "gather": [
        "I left something in {map}, and the {monster} carry it now. Bring it back.",
        "Old magic of mine is scattered in {map}. Search the {monster}.",
    ],
    "event": [
        "Courage is proven where many fight. Show me yours in the {event}.",
        "The {event} calls for fighters. Stand among them.",
    ],
    "invasion": [
        "Strangers march on our lands. Meet the {invasion}.",
        "Watch the sky for the {invasion}. Go when it comes.",
    ],
    "boss": [
        "A greater threat stirs in {map}. Bring others if you can.",
        "The {monster} leads the dark in {map}. Strike it down.",
    ],
    "milestone": [
        "This is a wall many never climb. The {monster} of {map} wait for you.",
    ],
}

# The quest items of the gather quests, all of item group 14: eight a chapter, in the order of the gather places.
# Each is a part of one monster and drops from it. The client's tools/quest_models/install.py writes the file.
ITEMS_FILE = OUTPUT.with_name("items.json")
ITEMS = json.loads(ITEMS_FILE.read_text(encoding="utf-8"))
ITEM_NAMES = {item["Number"]: item["Name"] for item in ITEMS}

# Stat points go to the hard quests only: 200 in the chain and 50 in the events of a chapter, 250 in all.
BOSS_STAT_POINTS = 10
MILESTONE_STAT_POINTS = [50, 100]
BLOOD_CASTLE_STAT_POINTS = [10, 10, 10, 20]
MILESTONES = [25, 50]
BOSSES = [10, 20, 30, 40, 45]

ZEN_PER_CHAPTER = 20_000_000
# The part of the current level which a quest pays, in percent; bosses and above pay whole levels instead.
HUNT_SHARE = 30
INVASION_SHARE = 50
BOSS_LEVELS = 1
MILESTONE_LEVELS = 3
BLOOD_CASTLE_LEVELS = 2
EVENT_LEVELS = 1
# Where the chain pays jewels, and which. The milestone places are left out, as their rewards fill the window.
JEWEL_PLACES = [4, 8, 10, 15, 20, 23, 29, 33, 35, 40, 45, 47, 49]
CHAIN_JEWELS = ["Chaos", "Bless", "Soul", "Chaos", "Bless", "Life", "Soul",
                "Chaos", "Bless", "Life", "Soul", "Chaos", "Creation"]
BLOOD_CASTLE_JEWELS = ["Bless", "Soul", "Chaos", "Life"]
# The first one follows the Ice Monster, whose shards it asks for.
GATHERS = [6, 12, 16, 22, 32, 36, 42, 46]

# How many pieces a gather quest asks for: a few in the first ones, then from ten up to a full stack.
FIRST_GATHERS = (3, 4, 5)
LOWEST_GATHER = 10
HIGHEST_GATHER = 50  # the durability of the quest items, which is the size of their stack

# Monsters of which only a few exist and which come back slowly: fewer pieces, which drop more often.
RARE_GATHERS = {59: (5, 0.5), 63: (3, 1.0)}

CHAPTERS = [
    {
        "resets": 0, "honor": 250,
        "hunting": [24, 22, 23, 21, 19, 20, 25, 17, 11, 15, 5, 13, 16, 9, 8, 10, 18],
        "bosses": [(25, 10), (25, 20), (18, 10), (18, 20), (18, 30)],
        "milestones": [(25, 100), (18, 200)],
        "pets": {},
        # A minigame with the wins it asks for, or an invasion monster with the kills.
        "events": [
            ("BloodCastle", 1), (43, 5), ("DevilSquare", 1), (413, 5), ("BloodCastle", 1), ("ChaosCastle", 1),
            (78, 5), ("DevilSquare", 1), ("BloodCastle", 2), (54, 5), ("DevilSquare", 2), (44, 1),
            ("BloodCastle", 2), ("DevilSquare", 2),
        ],
    },
    {
        "resets": 0, "honor": 750,
        "hunting": [45, 46, 47, 51, 52, 48, 36, 39, 34, 41, 37, 40, 35],
        "bosses": [(48, 10), (49, 2), (35, 10), (35, 20), (38, 3)],
        "milestones": [(49, 5), (38, 50)],
        "pets": {25: "Demon", 50: "Spirit"},
        "events": [
            ("BloodCastle", 2), (53, 3), ("DevilSquare", 2), (135, 1), ("BloodCastle", 3), ("IllusionTemple", 1),
            (79, 2), ("DevilSquare", 3), ("BloodCastle", 3), (55, 1), ("DevilSquare", 3), (1111, 5),
            ("ChaosCastle", 2), ("BloodCastle", 4), ("IllusionTemple", 2), ("DevilSquare", 4),
        ],
    },
    {
        "resets": 1, "honor": 1250,
        "hunting": [62, 60, 57, 58, 61, 69, 71, 147, 148, 146],
        "bosses": [(59, 3), (59, 5), (59, 10), (63, 2), (63, 3)],
        "milestones": [(63, 5), (77, 10)],
        "pets": {},
        "events": [
            ("BloodCastle", 3), (53, 5), ("DevilSquare", 3), (135, 2), ("BloodCastle", 3), ("IllusionTemple", 1),
            (78, 10), ("DevilSquare", 3), ("BloodCastle", 4), (44, 2), ("DevilSquare", 4), (1111, 8),
            ("ChaosCastle", 2), ("BloodCastle", 4), ("IllusionTemple", 2), ("DevilSquare", 4),
        ],
    },
    {
        "resets": 2, "honor": 1750,
        "hunting": [57, 58, 61, 71, 70, 73, 146, 144, 149, 74],
        "bosses": [(59, 10), (63, 5), (77, 10), (63, 8), (77, 15)],
        "milestones": [(77, 20), (59, 50)],
        "pets": {},
        "events": [
            ("BloodCastle", 4), (79, 3), ("DevilSquare", 4), (55, 2), ("BloodCastle", 4), ("IllusionTemple", 2),
            (54, 10), ("DevilSquare", 4), ("BloodCastle", 5), (135, 2), ("DevilSquare", 5), (1111, 10),
            ("ChaosCastle", 3), ("BloodCastle", 5), ("IllusionTemple", 3), ("DevilSquare", 5),
        ],
    },
    {
        "resets": 3, "honor": 2250,
        "hunting": [74, 72, 75, 145, 160, 308, 307, 306],
        "bosses": [(309, 5), (309, 10), (63, 10), (77, 25), (161, 1)],
        "milestones": [(309, 15), (309, 40)],
        "pets": {},
        "events": [
            ("BloodCastle", 5), (53, 8), ("DevilSquare", 5), (44, 3), ("BloodCastle", 5), ("IllusionTemple", 3),
            (79, 5), ("DevilSquare", 5), ("BloodCastle", 6), (55, 3), ("DevilSquare", 6), (1111, 12),
            ("ChaosCastle", 4), ("BloodCastle", 6), ("IllusionTemple", 3), ("DevilSquare", 6),
        ],
    },
]


def hunting_kills(position):
    kills = FIRST_KILLS + (LAST_KILLS - FIRST_KILLS) * (position - 1) / (CHAIN_LENGTH - 1)
    return int(kills / 5 + 0.5) * 5


def gather_count(index):
    """The pieces asked for by the gather quest with this index in the chain, counted from 0."""
    if index < len(FIRST_GATHERS):
        return FIRST_GATHERS[index]

    last = CHAIN_LENGTH // QUESTS_PER_CHAPTER * len(GATHERS) - 1
    rise = (HIGHEST_GATHER - LOWEST_GATHER) * (index - len(FIRST_GATHERS)) / (last - len(FIRST_GATHERS))
    return int(LOWEST_GATHER + rise + 0.5)


# From this chapter on (counted from 0), the hunts of one monster step up: owner, play-test of chapter 2.
FIRST_STEPPED_CHAPTER = 2
# How far the first and the last hunt of one monster lie below and above their average, by the number of hunts.
STEP_SPREAD = {2: 0.3, 3: 0.4, 4: 0.45}
WIDEST_SPREAD = 0.5


def step_up_repeats(quests):
    """Makes the hunts of the same monster clearly different, and keeps about the same kills in all."""
    hunts = [q for q in quests if q["Kills"] and q["ExperienceShare"] == HUNT_SHARE]
    for _, group in itertools.groupby(hunts, key=lambda q: q["Kills"][0]["Monster"]):
        run = list(group)
        if len(run) == 1:
            continue

        average = sum(q["Kills"][0]["Count"] for q in run) / len(run)
        spread = STEP_SPREAD.get(len(run), WIDEST_SPREAD)
        for index, quest in enumerate(run):
            factor = 1 + spread * (2 * index / (len(run) - 1) - 1)
            quest["Kills"][0]["Count"] = int(average * factor / 50 + 0.5) * 50


def map_of(monster):
    return next(name for name, monsters in MAPS.items() if monster in monsters)


def wrap(text):
    return ";".join(textwrap.wrap(text, width=LINE_WIDTH, break_long_words=False, break_on_hyphens=False))


def split(total, weights, step=1):
    """Splits a total by weight in whole steps, with largest remainders, so that the sum is exact."""
    steps = total // step
    exact = [steps * w / sum(weights) for w in weights]
    shares = [int(value) for value in exact]
    by_remainder = sorted(range(len(exact)), key=lambda i: (shares[i] - exact[i], i))
    for i in by_remainder[: steps - sum(shares)]:
        shares[i] += 1
    return [share * step for share in shares]


def split_honor(total):
    return split(total, [5 if i in MILESTONES else 2 if i in BOSSES else 1 for i in range(1, QUESTS_PER_CHAPTER + 1)])


def roman(number):
    result = ""
    for value, letters in [(50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I")]:
        while number >= value:
            result += letters
            number -= value
    return result


def plural(name):
    return name if name.endswith("s") else f"{name}s"


def quest_of(group, position, chapter, honor):
    """A quest of the chain or of the event line, without its goal."""
    return {
        "Group": group,
        "Position": position,
        "MinimumResets": chapter["resets"],
        "Kills": [],
        "Events": [],
        "Item": None,
        "SharesKills": True,  # players hunt together: a kill counts for every party member who is there
        "Money": 0,
        "ExperienceShare": 0,
        "Levels": 0,
        "StatPoints": 0,
        "Honor": honor,
        "Jewel": None,
        "Pet": None,
    }


def build():
    """The quests of the chain, followed by the ones of the event line."""
    quests = []
    event_quests = []
    titles = {}
    for chapter_index, chapter in enumerate(CHAPTERS):
        honor = split_honor(chapter["honor"])
        hunts = gathers = bosses = milestones = 0
        chapter_quests, chapter_events, zen_weights = [], [], []
        hunt_places = QUESTS_PER_CHAPTER - len(MILESTONES) - len(BOSSES) - len(GATHERS)
        last_hunted = chapter["hunting"][0]
        for place in range(1, QUESTS_PER_CHAPTER + 1):
            position = chapter_index * QUESTS_PER_CHAPTER + place
            quest = quest_of(CHAIN_GROUP, position, chapter, honor[place - 1])
            if place in MILESTONES or place in BOSSES:
                if place in MILESTONES:
                    monster, count = chapter["milestones"][milestones]
                    quest["StatPoints"] = MILESTONE_STAT_POINTS[milestones]
                    milestones += 1
                else:
                    monster, count = chapter["bosses"][bosses]
                    quest["StatPoints"] = BOSS_STAT_POINTS
                    bosses += 1
                quest["Kills"] = [{"Monster": monster, "Count": count}]
                title = MONSTERS[monster]
            elif place in GATHERS:
                index = chapter_index * len(GATHERS) + gathers
                item = ITEMS[index]
                gathers += 1
                count, chance = RARE_GATHERS.get(item["Monster"], (gather_count(index), None))
                quest["Item"] = {"Number": item["Number"], "Count": count, "DropMonster": item["Monster"]}
                if chance:
                    quest["Item"]["DropChance"] = chance
                title = item["Name"]
            else:
                last_hunted = chapter["hunting"][hunts * len(chapter["hunting"]) // hunt_places]
                hunts += 1
                quest["Kills"] = [{"Monster": last_hunted, "Count": hunting_kills(position)}]
                title = MONSTERS[last_hunted]

            titles[title] = titles.get(title, 0) + 1
            quest["Title"] = title if titles[title] == 1 else f"{title} {roman(titles[title])}"

            if place in MILESTONES:
                quest["Levels"] = MILESTONE_LEVELS
                zen_weights.append(5)
            elif place in BOSSES:
                quest["Levels"] = BOSS_LEVELS
                zen_weights.append(2)
            else:
                quest["ExperienceShare"] = HUNT_SHARE
                zen_weights.append(1)
            if place in JEWEL_PLACES:
                quest["Jewel"] = CHAIN_JEWELS[JEWEL_PLACES.index(place)]
            quest["Pet"] = chapter["pets"].get(place)

            chapter_quests.append(quest)

        if chapter_index >= FIRST_STEPPED_CHAPTER:
            step_up_repeats(chapter_quests)

        # The event quests are in a line of their own, so that they never block the chain.
        blood_castles = 0
        for goal, count in chapter["events"]:
            extra = quest_of(EVENT_GROUP, len(event_quests) + len(chapter_events) + 1, chapter, honor[0])
            weight = 1
            if goal in EVENT_NAMES:
                extra["Events"] = [{"Type": goal, "Level": 1, "Count": count}]
                name = EVENT_NAMES[goal]
                extra["Levels"] = EVENT_LEVELS
                if goal == "BloodCastle":
                    extra["Levels"] = BLOOD_CASTLE_LEVELS
                    extra["StatPoints"] = BLOOD_CASTLE_STAT_POINTS[blood_castles]
                    extra["Jewel"] = BLOOD_CASTLE_JEWELS[blood_castles]
                    blood_castles += 1
                    weight = 2
            else:
                extra["Kills"] = [{"Monster": goal, "Count": count}]
                extra["ExperienceShare"] = INVASION_SHARE
                name = MONSTERS[goal]

            titles[name] = titles.get(name, 0) + 1
            extra["Title"] = name if titles[name] == 1 else f"{name} {roman(titles[name])}"
            chapter_events.append(extra)
            zen_weights.append(weight)

        for quest, zen in zip(chapter_quests + chapter_events, split(ZEN_PER_CHAPTER, zen_weights, 1000)):
            quest["Money"] = zen
        quests += chapter_quests
        event_quests += chapter_events

    return quests + event_quests


def texts(quests):
    """The texts of the quest window, in the form which the client's export_chapter.py reads."""
    result = []
    used = {kind: 0 for kind in OFFERS}
    for quest in quests:
        position = quest["Position"]
        line = "chain" if quest["Group"] == CHAIN_GROUP else "event"
        place = (position - 1) % QUESTS_PER_CHAPTER + 1
        values = {}
        if quest["Item"]:
            kind, item = "gather", quest["Item"]
            monster = item["DropMonster"]
            name = ITEM_NAMES[item["Number"]]
            many = plural(name)
            task = f"Collect {item['Count']} {many} from the {MONSTERS[monster]} in {map_of(monster)}."
            summary = f"Return to Roland with the {many}."
        elif quest["Events"]:
            kind, event = "event", quest["Events"][0]
            values = {"event": EVENT_NAMES[event["Type"]]}
            times = "once" if event["Count"] == 1 else f"{event['Count']} times"
            # A party of two can't both win these: it's enough to stay until the end.
            verb, verbing = TO_THE_END.get(event["Type"], ("Win", "winning"))
            task = f"{verb} {values['event']} {times}, then return to Roland."
            summary = f"Return to Roland after {verbing} {values['event']}."
        elif quest["Kills"][0]["Monster"] in INVASIONS:
            kind, kill = "invasion", quest["Kills"][0]
            monster = kill["Monster"]
            values = {"invasion": INVASIONS[monster]}
            task = f"Defeat {kill['Count']} {MONSTERS[monster]} during the {INVASIONS[monster]}."
            summary = f"Return to Roland after the {INVASIONS[monster]}."
        else:
            kind = "milestone" if place in MILESTONES else "boss" if place in BOSSES else "hunt"
            kill = quest["Kills"][0]
            monster = kill["Monster"]
            task = f"Defeat {kill['Count']} {MONSTERS[monster]} in {map_of(monster)}."
            summary = f"Return to Roland after defeating {MONSTERS[monster]}."

        if kind not in ("event", "invasion"):
            values = {"monster": MONSTERS[monster], "map": map_of(monster)}

        offer = OFFERS[kind][used[kind] % len(OFFERS[kind])].format(**values)
        used[kind] += 1
        result.append({
            "Id": f"{line}-{position:04}",
            "Group": quest["Group"],
            "Number": 3 * position - 2,
            "Title": quest["Title"],
            "Offer": wrap(offer),
            "Task": wrap(task),
            "Refuse": wrap("Come back when you are ready. (The quest has been cancelled.)"),
            "Summary": wrap(summary),
        })

    return result


if __name__ == "__main__":
    OUTPUT.write_text(json.dumps(build(), indent=2) + "\n", encoding="utf-8", newline="\r\n")
    TEXTS.write_text(json.dumps(texts(build()), indent=2) + "\n", encoding="utf-8", newline="\r\n")
