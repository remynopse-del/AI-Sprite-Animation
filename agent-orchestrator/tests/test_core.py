import tempfile
import unittest
from pathlib import Path

from spritemotion_agents.core import Task, PlanError, build_plan, load_tasks
from spritemotion_agents.queue import TaskQueue


class PlannerTests(unittest.TestCase):
    def test_parallel_independent_tasks_share_wave(self):
        tasks = [
            Task("a", "A", "android-runtime", "x", owns_paths=("android/a",)),
            Task("b", "B", "export", "x", owns_paths=("docs/export-contract",)),
        ]
        self.assertEqual(build_plan(tasks).waves, [["a", "b"]])

    def test_overlapping_paths_are_serialized(self):
        tasks = [
            Task("a", "A", "android-runtime", "x", owns_paths=("android/app",)),
            Task("b", "B", "android-runtime", "x", owns_paths=("android/app/src",)),
        ]
        self.assertEqual(build_plan(tasks).waves, [["a"], ["b"]])

    def test_dependencies_create_waves(self):
        tasks = [
            Task("a", "A", "android-runtime", "x"),
            Task("b", "B", "animation", "x", depends_on=("a",)),
        ]
        self.assertEqual(build_plan(tasks).waves, [["a"], ["b"]])

    def test_cycle_is_rejected(self):
        tasks = [
            Task("a", "A", "android-runtime", "x", depends_on=("b",)),
            Task("b", "B", "animation", "x", depends_on=("a",)),
        ]
        with self.assertRaises(PlanError):
            build_plan(tasks)

    def test_rejects_read_only_agent_write_paths(self):
        tasks = [Task("a", "A", "qa-preservation", "x", owns_paths=("src",))]
        with self.assertRaises(PlanError):
            build_plan(tasks)

    def test_rejects_path_traversal(self):
        tasks = [Task("a", "A", "android-runtime", "x", owns_paths=("../secrets",))]
        with self.assertRaises(PlanError):
            build_plan(tasks)

    def test_rejects_unrelated_project_paths(self):
        tasks = [Task("a", "A", "android-runtime", "x", owns_paths=("-LAW-Dungeon/src",))]
        with self.assertRaises(PlanError):
            build_plan(tasks)

    def test_rejects_paths_outside_agent_allowlist(self):
        tasks = [Task("a", "A", "android-runtime", "x", owns_paths=("web-companion/export",))]
        with self.assertRaises(PlanError):
            build_plan(tasks)

    def test_task_file_is_valid(self):
        path = Path(__file__).parents[1] / "tasks.json"
        self.assertEqual(len(load_tasks(str(path))), 4)


class QueueTests(unittest.TestCase):
    def test_approval_is_explicit_and_stateful(self):
        task = Task("a", "A", "android-runtime", "x")
        with tempfile.TemporaryDirectory() as temp:
            queue = TaskQueue(str(Path(temp) / "queue.sqlite3"))
            self.assertEqual(queue.enqueue([task]), 1)
            with self.assertRaises(ValueError):
                queue.approve("a", "")
            queue.approve("a", "repository-owner")
            self.assertEqual(queue.list_tasks()[0]["status"], "approved")
            self.assertEqual(queue.list_tasks()[0]["approval_actor"], "repository-owner")


if __name__ == "__main__":
    unittest.main()
