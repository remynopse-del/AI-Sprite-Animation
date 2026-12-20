"""Small SQLite task ledger. It records approvals; it never launches agents."""
from __future__ import annotations

import sqlite3
from pathlib import Path
from .core import Task, validate_tasks


class TaskQueue:
    def __init__(self, database: str = ".spritemotion/agent-queue.sqlite3"):
        self.database = database
        Path(database).parent.mkdir(parents=True, exist_ok=True)
        with self._connect() as db:
            db.execute("""
                CREATE TABLE IF NOT EXISTS tasks (
                    task_id TEXT PRIMARY KEY,
                    title TEXT NOT NULL,
                    agent TEXT NOT NULL,
                    status TEXT NOT NULL,
                    approval_actor TEXT,
                    payload TEXT NOT NULL
                )
            """)

    def _connect(self):
        db = sqlite3.connect(self.database)
        db.execute("PRAGMA journal_mode=WAL")
        db.execute("PRAGMA foreign_keys=ON")
        return db

    def enqueue(self, tasks: list[Task]) -> int:
        validate_tasks(tasks)
        inserted = 0
        with self._connect() as db:
            for task in tasks:
                cursor = db.execute(
                    "INSERT OR IGNORE INTO tasks(task_id,title,agent,status,payload) VALUES(?,?,?,?,?)",
                    (task.id, task.title, task.agent, "proposed",
                     __import__("json").dumps(task.__dict__)),
                )
                inserted += cursor.rowcount
        return inserted

    def approve(self, task_id: str, actor: str) -> None:
        if not actor.strip():
            raise ValueError("An approval actor is required")
        with self._connect() as db:
            cursor = db.execute(
                "UPDATE tasks SET status='approved', approval_actor=? "
                "WHERE task_id=? AND status='proposed'",
                (actor, task_id),
            )
            if cursor.rowcount != 1:
                raise ValueError(f"Task {task_id!r} is missing or not in proposed state")

    def list_tasks(self) -> list[dict]:
        with self._connect() as db:
            rows = db.execute(
                "SELECT task_id,title,agent,status,approval_actor FROM tasks ORDER BY task_id"
            ).fetchall()
        keys = ("id", "title", "agent", "status", "approval_actor")
        return [dict(zip(keys, row)) for row in rows]
