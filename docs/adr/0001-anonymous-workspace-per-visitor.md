# Anonymous workspace per visitor

The demo is public and has no login, so a single shared dataset would let any visitor deface what the next one sees. Each visitor instead gets a Workspace, identified by an anonymous cookie, seeded with sample data and wiped after 24 idle hours. It takes the place of the original project's `UserId` ownership, so the same per-record query filters keep visitors apart.

## Considered Options

- **Shared data with a scheduled reset**: simpler, but offensive edits stay visible until the next reset.
- **Read-only data**: safe, but it hides the create and edit features the demo exists to show.
