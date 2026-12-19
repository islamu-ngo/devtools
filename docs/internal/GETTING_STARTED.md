# Local Getting Started

## What is available

This checkout contains repository policies, brand assets and documentation. No solution or executable project has been added. There is no tool restore, build, container, account or credential prerequisite for reviewing the current work.

1. Read the [project context](PROJECT.md) and [repository map](../../PROJECTS.md).
2. Read the [public getting-started guide](../public/getting-started.md) as a contributor unfamiliar with the project. Note what the guide promises today.
3. Follow the [request walkthrough](DEVELOPER_GUIDE.md). Pick one adverse case and trace whether a person, a terminal and a machine would all reach the same conclusion.
4. Read the [contribution constitution](../../AGENTS.md) and [contribution guidelines](../../CONTRIBUTING.md) before proposing a change.

## Check a documentation edit

From the repository root, `git status --short --untracked-files=all` identifies new files that normal diffs omit. Check tracked and staged edits separately with `git diff --check` and `git diff --cached --check`. Inspect new files directly. The commands do not validate references or rendering.

Open the root README and both documentation tracks in a Markdown preview. Check filename case, heading anchors, reference labels, table columns, code fences, the logo and image alternatives. Follow links from a page in a nested directory. A link that works from the repository root may resolve differently on that page.

Check that a clean clone does not require the contents of `dev/active/` or `dev/report/`. The private workbench may contain useful research, but published guidance must stand alone.

## When executable projects arrive

The first executable contribution should place its real prerequisites and commands in [PROJECTS.md](../../PROJECTS.md), make the SDK and dependency policy explicit, and demonstrate verification with real output. Do not copy a build command from another repository or advertise a successful installation because a similarly named tool resolves globally.

[Testing strategy](TESTING.md) · [Documentation architecture](DOCUMENTATION_ARCHITECTURE.md)
