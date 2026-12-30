"""Tests for the quest window texts of the story chain."""
import json
import unittest

import generate

FIELDS = ("Offer", "Task", "Refuse", "Summary")


class TextsTest(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.quests = generate.build()
        cls.texts = generate.texts(cls.quests)

    def test_every_quest_has_an_entry(self):
        chain = [t for t in self.texts if t["Group"] == 102]
        events = [t for t in self.texts if t["Group"] == 103]
        self.assertEqual(len(self.texts), 328)
        self.assertEqual([t["Number"] for t in chain], list(range(1, 749, 3)))
        self.assertEqual([t["Number"] for t in events], list(range(1, 233, 3)))
        self.assertEqual(len({t["Title"] for t in self.texts}), 328)

    def test_gather_counts_climb(self):
        counts = [q["Item"]["Count"] for q in self.quests if q["Item"] and q["Item"]["DropMonster"] not in generate.RARE_GATHERS]
        self.assertEqual(counts[:4], [3, 4, 5, 10])
        self.assertEqual(counts, sorted(counts))
        self.assertEqual(generate.gather_count(159), 50, "the last one of the chain fills a stack")

    def test_events_are_only_in_their_own_line(self):
        for quest in self.quests:
            invasion = any(kill["Monster"] in generate.INVASIONS for kill in quest["Kills"])
            self.assertEqual(bool(quest["Events"]) or invasion, quest["Group"] == 103, quest["Title"])

    def test_texts_fit_the_window(self):
        for text in self.texts:
            self.assertLessEqual(len(text["Title"]), 28, text["Title"])
            for field in FIELDS:
                lines = text[field].split(";")
                self.assertLessEqual(len(lines), 4, text[field])
                for line in lines:
                    self.assertTrue(0 < len(line) <= 34, repr(line))

    def test_the_task_says_what_to_do_and_where(self):
        for quest, text in zip(self.quests, self.texts):
            task = text["Task"].replace(";", " ")
            if quest["Item"]:
                item = generate.ITEM_NAMES[quest["Item"]["Number"]]
                monster = quest["Item"]["DropMonster"]
                expected = [str(quest["Item"]["Count"]), item, generate.MONSTERS[monster], generate.map_of(monster)]
            elif quest["Events"]:
                event = quest["Events"][0]
                expected = [generate.EVENT_NAMES[event["Type"]]]
                expected.append("once" if event["Count"] == 1 else f"{event['Count']} times")
            else:
                monster = quest["Kills"][0]["Monster"]
                where = generate.INVASIONS.get(monster) or generate.map_of(monster)
                expected = [str(quest["Kills"][0]["Count"]), generate.MONSTERS[monster], where]
            for part in expected:
                self.assertIn(part, task)

    def test_maps(self):
        self.assertEqual(
            [generate.map_of(n) for n in (24, 18, 49, 38)], ["Devias", "Dungeon", "Atlans", "Lost Tower"])
        for number in set(generate.MONSTERS) - set(generate.INVASIONS):
            self.assertTrue(generate.map_of(number))

    def test_the_written_file_is_current(self):
        self.assertEqual(json.loads(generate.TEXTS.read_text(encoding="utf-8")), self.texts)


if __name__ == "__main__":
    unittest.main()
