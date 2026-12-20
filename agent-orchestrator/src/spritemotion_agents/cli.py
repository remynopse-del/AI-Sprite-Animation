"""Command-line interface for planning and approving agent work."""
from __future__ import annotations

import argparse
import json
from .core import build_plan, load_tasks
from .queue import TaskQueue


def main() -> None:
    parser = argparse.ArgumentParser(prog="spritemotion-agents")
    sub = parser.add_subparsers(dest="command", required=True)

    plan_cmd = sub.add_parser("plan", help="validate tasks and print conflict-aware waves")
    plan_cmd.add_argument("task_file")

    queue_cmd = sub.add_parser("enqueue", help="record tasks in the local SQLite ledger")
    queue_cmd.add_argument("task_file")
    queue_cmd.add_argument("--database", default=".spritemotion/agent-queue.sqlite3")

    list_cmd = sub.add_parser("list", help="list locally recorded tasks")
    list_cmd.add_argument("--database", default=".spritemotion/agent-queue.sqlite3")

    approve_cmd = sub.add_parser("approve", help="record human approval for a proposed task")
    approve_cmd.add_argument("task_id")
    approve_cmd.add_argument("--actor", required=True)
    approve_cmd.add_argument("--database", default=".spritemotion/agent-queue.sqlite3")

    args = parser.parse_args()
    if args.command == "plan":
        tasks = load_tasks(args.task_file)
        print(json.dumps(build_plan(tasks).as_dict(), indent=2))
    elif args.command == "enqueue":
        tasks = load_tasks(args.task_file)
        print(json.dumps({"inserted": TaskQueue(args.database).enqueue(tasks)}))
    elif args.command == "list":
        print(json.dumps(TaskQueue(args.database).list_tasks(), indent=2))
    elif args.command == "approve":
        TaskQueue(args.database).approve(args.task_id, args.actor)
        print(json.dumps({"approved": args.task_id, "actor": args.actor}))
