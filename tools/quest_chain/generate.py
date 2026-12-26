"""Writes the data file of the story chain of Roland the Quest Master.

Tune the numbers here and run "python tools/quest_chain/generate.py" from the repository root. The server installs
the file with StoryChainUpdatePlugIn; a change after the install needs its own update.
"""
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
    17: "Cyclops", 11: "Ghost", 15: "Skeleton Archer", 5: "Hell Hound", 13: "Hell Spider", 16: "Elite Skeleton",
    9: "Thunder Lich", 8: "Poison Bull", 10: "Dark Knight", 18: "Gorgon",
    45: "Bahamut", 46: "Vepar", 47: "Valkyrie", 51: "Great Bahamut", 52: "Silver Valkyrie", 48: "Lizard King",
    36: "Shadow", 39: "Poison Shadow", 34: "Cursed Wizard", 41: "Death Cow", 37: "Devil", 40: "Death Knight",
    35: "Death Gorgon", 49: "Hydra", 38: "Balrog",
}

MAPS = {
    "Devias": (19, 20, 21, 22, 23, 24, 25),
    "Dungeon": (5, 8, 9, 10, 11, 13, 15, 16, 17, 18),
    "Lost Tower": (34, 35, 36, 37, 38, 39, 40, 41),
    "Atlans": (45, 46, 47, 48, 49, 51, 52),
}

EVENT_NAMES = {"BloodCastle": "Blood Castle", "DevilSquare": "Devil Square"}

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
EVENT_STAT_POINTS = [0, 10, 0, 10, 0, 10, 0, 20]
MILESTONES = [25, 50]
BOSSES = [10, 20, 30, 40, 45]
EVENTS = [6, 14, 18, 28, 34, 38, 44, 48]
# The first one follows the Ice Monster, whose shards it asks for.
GATHERS = [6, 12, 16, 22, 32, 36, 42, 46]

# How many pieces a gather quest asks for: a few in the first ones, then from ten up to a full stack.
FIRST_GATHERS = (3, 4, 5)
LOWEST_GATHER = 10
HIGHEST_GATHER = 50  # the durability of the quest items, which is the size of their stack

CHAPTERS = [
    {
        "resets": 0, "honor": 250, "money": 100_000, "experience": 100_000,
        "hunting": [24, 22, 23, 21, 19, 20, 25, 17, 11, 15, 5, 13, 16, 9, 8, 10, 18],
        "bosses": [(25, 10), (25, 20), (18, 10), (18, 20), (18, 30)],
        "milestones": [(25, 100), (18, 200)],
        "event_counts": [1, 1, 1, 1, 2, 2, 3, 3],
    },
    {
        "resets": 0, "honor": 750, "money": 150_000, "experience": 500_000,
        "hunting": [45, 46, 47, 51, 52, 48, 36, 39, 34, 41, 37, 40, 35],
        "bosses": [(48, 10), (49, 2), (35, 10), (35, 20), (38, 3)],
        "milestones": [(49, 5), (38, 10)],
        "event_counts": [2, 2, 3, 3, 3, 3, 4, 4],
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


def map_of(monster):
    return next(name for name, monsters in MAPS.items() if monster in monsters)


def wrap(text):
    return ";".join(textwrap.wrap(text, width=LINE_WIDTH, break_long_words=False, break_on_hyphens=False))


def split_honor(total):
    """Splits the Honour Points of a chapter by weight, with largest remainders, so that the sum is exact."""
    weights = [5 if i in MILESTONES else 2 if i in BOSSES else 1 for i in range(1, QUESTS_PER_CHAPTER + 1)]
    exact = [total * w / sum(weights) for w in weights]
    shares = [int(value) for value in exact]
    by_remainder = sorted(range(len(exact)), key=lambda i: (shares[i] - exact[i], i))
    for i in by_remainder[: total - sum(shares)]:
        shares[i] += 1
    return shares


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
        "SharesKills": False,
        "Money": chapter["money"],
        "Experience": chapter["experience"],
        "StatPoints": 0,
        "Honor": honor,
        "Jewel": None,
    }


def build():
    """The quests of the chain, followed by the ones of the event line."""
    quests = []
    event_quests = []
    titles = {}
    for chapter_index, chapter in enumerate(CHAPTERS):
        honor = split_honor(chapter["honor"])
        hunts = events = gathers = bosses = milestones = 0
        hunt_places = QUESTS_PER_CHAPTER - len(MILESTONES) - len(BOSSES) - len(GATHERS)
        last_hunted = chapter["hunting"][0]
        for place in range(1, QUESTS_PER_CHAPTER + 1):
            position = chapter_index * QUESTS_PER_CHAPTER + place
            quest = quest_of(CHAIN_GROUP, position, chapter, honor[place - 1])
            if place in EVENTS:
                # The event quest of this place is in a line of its own, so that it never blocks the chain.
                event = ["BloodCastle", "DevilSquare"][events % 2]
                extra = quest_of(EVENT_GROUP, len(event_quests) + 1, chapter, honor[place - 1])
                extra["Events"] = [{"Type": event, "Level": 1, "Count": chapter["event_counts"][events]}]
                extra["StatPoints"] = EVENT_STAT_POINTS[events]
                events += 1
                name = EVENT_NAMES[event]
                titles[name] = titles.get(name, 0) + 1
                extra["Title"] = name if titles[name] == 1 else f"{name} {roman(titles[name])}"
                event_quests.append(extra)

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
                quest["SharesKills"] = True
                title = MONSTERS[monster]
            elif place in GATHERS:
                index = chapter_index * len(GATHERS) + gathers
                item = ITEMS[index]
                gathers += 1
                quest["Item"] = {"Number": item["Number"], "Count": gather_count(index), "DropMonster": item["Monster"]}
                title = item["Name"]
            else:
                last_hunted = chapter["hunting"][hunts * len(chapter["hunting"]) // hunt_places]
                hunts += 1
                quest["Kills"] = [{"Monster": last_hunted, "Count": hunting_kills(position)}]
                title = MONSTERS[last_hunted]

            titles[title] = titles.get(title, 0) + 1
            quest["Title"] = title if titles[title] == 1 else f"{title} {roman(titles[title])}"

            if place % 10 == 0:
                quest["Jewel"] = "Bless" if place % 20 == 10 else "Soul"

            quests.append(quest)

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
            values["event"] = EVENT_NAMES[event["Type"]]
            times = "once" if event["Count"] == 1 else f"{event['Count']} times"
            task = f"Win {values['event']} {times}, then return to Roland."
            summary = f"Return to Roland after winning {values['event']}."
        else:
            kind = "milestone" if place in MILESTONES else "boss" if place in BOSSES else "hunt"
            kill = quest["Kills"][0]
            monster = kill["Monster"]
            task = f"Defeat {kill['Count']} {MONSTERS[monster]} in {map_of(monster)}."
            summary = f"Return to Roland after defeating {MONSTERS[monster]}."

        if "event" not in values:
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
