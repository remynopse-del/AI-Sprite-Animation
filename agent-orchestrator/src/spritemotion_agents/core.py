"""Deterministic task validation and conflict-aware parallel planning.

This module does not execute model calls or shell commands. It produces a
reviewable plan for an explicitly configured agent runtime.
"""
from __future__ import annotations

from dataclasses import dataclass, field
from pathlib import PurePosixPath
from typing import Iterable
import json


AGENTS = {
    "coordinator", "android-runtime", "rig-editor", "animation",
    "export", "ai-research", "qa-preservation",
}
READ_ONLY_AGENTS = {"coordinator", "ai-research", "qa-preservation"}
FORBIDDEN_ROOTS = {
    ".git", ".env", ".secrets", "secrets",
    ".github/workflows/secrets", "Jiggle-Physics-Workflow",
    "LAW-Dungeon", "-LAW-Dungeon",
}
WRITE_ALLOWLIST = {
    "android-runtime": (
        "android/", "web-companion/native/", "docs/native-runtime/",
        "docs/OPENBONE_ANDROID_INTEGRATION.md", "docs/ANDROID_BUILD_AND_DEVICE_TESTS.md",
    ),
    "rig-editor": ("web-companion/rig/", "docs/rig-editor/"),
    "animation": ("web-companion/animation/", "package/Runtime/", "docs/animation/"),
    "export": ("web-companion/export/", "docs/export-contract/"),
}


class PlanError(ValueError):
    """Raised when a task plan violates project policy."""


@dataclass(frozen=True)
class Task:
    id: str
    title: str
    agent: str
    description: str
    depends_on: tuple[str, ...] = ()
    owns_paths: tuple[str, ...] = ()
    acceptance: tuple[str, ...] = ()
    status: str = "proposed"

    @classmethod
    def from_dict(cls, raw: dict) -> "Task":
        required = ("id", "title", "agent", "description")
        missing = [key for key in required if not raw.get(key)]
        if missing:
            raise PlanError(f"Task missing required fields: {', '.join(missing)}")
        return cls(
            id=str(raw["id"]),
            title=str(raw["title"]),
            agent=str(raw["agent"]),
            description=str(raw["description"]),
            depends_on=tuple(raw.get("depends_on", ())),
            owns_paths=tuple(raw.get("owns_paths", ())),
            acceptance=tuple(raw.get("acceptance", ())),
            status=str(raw.get("status", "proposed")),
        )


@dataclass
class Plan:
    waves: list[list[str]] = field(default_factory=list)

    def as_dict(self) -> dict:
        return {"waves": self.waves, "parallelism": max((len(w) for w in self.waves), default=0)}


def _normal_path(value: str) -> str:
    path = PurePosixPath(value)
    if path.is_absolute() or ".." in path.parts or not value.strip():
        raise PlanError(f"Unsafe or invalid owned path: {value!r}")
    normalized = str(path)
    if any(
        segment in {".git", ".env", ".secrets", "secrets"}
        for segment in path.parts
    ) or any(normalized == root or normalized.startswith(root + "/") for root in FORBIDDEN_ROOTS):
        raise PlanError(f"Task may not own protected path: {value}")
    return normalized.rstrip("/")


def _paths_overlap(left: str, right: str) -> bool:
    return left == right or left.startswith(right + "/") or right.startswith(left + "/")


def validate_tasks(tasks: Iterable[Task]) -> dict[str, Task]:
    by_id: dict[str, Task] = {}
    for task in tasks:
        if task.id in by_id:
            raise PlanError(f"Duplicate task id: {task.id}")
        if task.agent not in AGENTS:
            raise PlanError(f"Unknown agent {task.agent!r} in task {task.id}")
        if task.status not in {"proposed", "approved", "dispatched", "in_progress", "review", "done", "blocked"}:
            raise PlanError(f"Invalid status {task.status!r} in task {task.id}")
        if task.agent in READ_ONLY_AGENTS and task.owns_paths:
            raise PlanError(f"Read-only agent {task.agent} cannot own write paths ({task.id})")
        for path in task.owns_paths:
            normalized = _normal_path(path)
            if not any(
                normalized == prefix.rstrip("/") or normalized.startswith(prefix)
                for prefix in WRITE_ALLOWLIST.get(task.agent, ())
            ):
                raise PlanError(f"Agent {task.agent} is not allowed to own path: {path}")
        if len(set(task.depends_on)) != len(task.depends_on):
            raise PlanError(f"Duplicate dependency in task {task.id}")
        by_id[task.id] = task

    for task in by_id.values():
        unknown = set(task.depends_on) - by_id.keys()
        if unknown:
            raise PlanError(f"Task {task.id} has unknown dependencies: {sorted(unknown)}")
        if task.id in task.depends_on:
            raise PlanError(f"Task {task.id} cannot depend on itself")
    return by_id


def build_plan(tasks: Iterable[Task], include_proposed: bool = True) -> Plan:
    by_id = validate_tasks(tasks)
    pending = {
        task_id for task_id, task in by_id.items()
        if task.status in ({"proposed", "approved"} if include_proposed else {"approved"})
    }
    completed: set[str] = {
        task_id for task_id, task in by_id.items() if task.status == "done"
    }
    waves: list[list[str]] = []

    while pending:
        ready = sorted(
            task_id for task_id in pending
            if set(by_id[task_id].depends_on).issubset(completed)
        )
        if not ready:
            blocked = {task_id: list(by_id[task_id].depends_on) for task_id in sorted(pending)}
            raise PlanError(f"Dependency cycle or blocked dependency graph: {blocked}")

        # Greedy deterministic packing: tasks with overlapping file ownership
        # are placed in different waves; independent work may run concurrently.
        wave: list[str] = []
        claimed_paths: list[str] = []
        for task_id in ready:
            paths = [_normal_path(p) for p in by_id[task_id].owns_paths]
            if any(_paths_overlap(p, used) for p in paths for used in claimed_paths):
                continue
            wave.append(task_id)
            claimed_paths.extend(paths)

        if not wave:
            raise PlanError(f"Unable to schedule ready tasks without file conflicts: {ready}")
        waves.append(wave)
        pending.difference_update(wave)
        completed.update(wave)

    return Plan(waves=waves)


def load_tasks(path: str) -> list[Task]:
    with open(path, "r", encoding="utf-8") as handle:
        payload = json.load(handle)
    raw_tasks = payload.get("tasks") if isinstance(payload, dict) else payload
    if not isinstance(raw_tasks, list):
        raise PlanError("Task file must contain a list or an object with a 'tasks' list")
    return [Task.from_dict(item) for item in raw_tasks]
