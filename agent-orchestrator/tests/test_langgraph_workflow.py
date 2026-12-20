import tempfile
import unittest
from pathlib import Path

try:
    from langgraph.checkpoint.memory import InMemorySaver
    from langgraph.types import Command
    from spritemotion_agents.langgraph_workflow import build_approval_workflow
except ImportError:
    InMemorySaver = None


@unittest.skipIf(InMemorySaver is None, "optional LangGraph extra not installed")
class LangGraphApprovalTests(unittest.TestCase):
    def test_workflow_pauses_then_resumes_with_human_approval(self):
        task_file = Path(__file__).parents[1] / "tasks.json"
        graph = build_approval_workflow(InMemorySaver())
        config = {"configurable": {"thread_id": "test-approval-thread"}}
        paused = graph.invoke({"task_file": str(task_file)}, config)
        self.assertIn("__interrupt__", paused)
        resumed = graph.invoke(
            Command(resume={"approved": True, "actor": "test-maintainer"}),
            config,
        )
        self.assertTrue(resumed["approved"])
        self.assertEqual(resumed["approval_actor"], "test-maintainer")
        self.assertIn("dispatch remains", resumed["message"])


if __name__ == "__main__":
    unittest.main()
