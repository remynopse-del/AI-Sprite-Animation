"""Optional LangGraph approval workflow.

The graph validates and plans work, then pauses for a human decision. It
intentionally has no code-execution or agent-dispatch node yet.
"""
from __future__ import annotations

from typing import TypedDict, Any
from langgraph.graph import StateGraph, START, END
from langgraph.types import interrupt

from .core import build_plan, load_tasks, validate_tasks


class AgentWorkflowState(TypedDict, total=False):
    task_file: str
    tasks: list[dict[str, Any]]
    plan: dict[str, Any]
    approved: bool
    approval_actor: str
    message: str


def build_approval_workflow(checkpointer):
    def validate_node(state: AgentWorkflowState):
        tasks = load_tasks(state["task_file"])
        validate_tasks(tasks)
        return {
            "tasks": [
                {
                    "id": task.id,
                    "title": task.title,
                    "agent": task.agent,
                    "description": task.description,
                    "depends_on": list(task.depends_on),
                    "owns_paths": list(task.owns_paths),
                    "acceptance": list(task.acceptance),
                    "status": task.status,
                }
                for task in tasks
            ]
        }

    def plan_node(state: AgentWorkflowState):
        from .core import Task
        tasks = [Task.from_dict(item) for item in state["tasks"]]
        return {"plan": build_plan(tasks).as_dict()}

    def approval_node(state: AgentWorkflowState):
        # No side effects occur before interrupt: the node safely restarts
        # from its beginning when a human resumes the checkpoint.
        decision = interrupt({
            "kind": "human_approval_required",
            "plan": state["plan"],
            "message": "Approve this task plan before any worker can be dispatched.",
        })
        if not isinstance(decision, dict) or decision.get("approved") is not True:
            return {"approved": False, "message": "Plan was not approved; no agents were dispatched."}
        actor = str(decision.get("actor", "")).strip()
        if not actor:
            return {"approved": False, "message": "Approval actor is required; no agents were dispatched."}
        return {"approved": True, "approval_actor": actor, "message": "Plan approved; dispatch remains a separate gated step."}

    builder = StateGraph(AgentWorkflowState)
    builder.add_node("validate", validate_node)
    builder.add_node("plan", plan_node)
    builder.add_node("approval", approval_node)
    builder.add_edge(START, "validate")
    builder.add_edge("validate", "plan")
    builder.add_edge("plan", "approval")
    builder.add_edge("approval", END)
    return builder.compile(checkpointer=checkpointer)
