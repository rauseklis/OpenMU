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
        self.assertEqual([t["Number"] for t in self.texts], list(range(1, 299, 3)))
        self.assertTrue(all(t["Group"] == 102 for t in self.texts))
        self.assertEqual(len({t["Title"] for t in self.texts}), 100)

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
                item = dict(generate.QUEST_ITEMS)[quest["Item"]["Number"]]
                monster = quest["Item"]["DropMonster"]
                expected = [str(quest["Item"]["Count"]), item, generate.MONSTERS[monster], generate.map_of(monster)]
            elif quest["Kills"]:
                monster = quest["Kills"][0]["Monster"]
                expected = [str(quest["Kills"][0]["Count"]), generate.MONSTERS[monster], generate.map_of(monster)]
            else:
                event = quest["Events"][0]
                expected = [{"BloodCastle": "Blood Castle", "DevilSquare": "Devil Square"}[event["Type"]]]
                expected.append("once" if event["Count"] == 1 else f"{event['Count']} times")
            for part in expected:
                self.assertIn(part, task)

    def test_maps(self):
        self.assertEqual(
            [generate.map_of(n) for n in (24, 18, 49, 38)], ["Devias", "Dungeon", "Atlans", "Lost Tower"])
        for number in generate.MONSTERS:
            self.assertTrue(generate.map_of(number))

    def test_the_written_file_is_current(self):
        self.assertEqual(json.loads(generate.TEXTS.read_text(encoding="utf-8")), self.texts)


if __name__ == "__main__":
    unittest.main()
