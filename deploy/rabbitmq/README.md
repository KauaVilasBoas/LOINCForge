# RabbitMQ definitions

`definitions.json` holds what the broker between the core and the AI service needs today: the `loincforge.events`
topic exchange and one user per service with what it may do. `90-loincforge.conf` tells the broker to import the file
at every start, before it accepts connections. The import adds what is missing and does not delete what the broker
already holds.

| User | Configure | Write | Read | Topic write on `loincforge.events` |
|---|---|---|---|---|
| `loincforge-core` | nothing | `loincforge.events` | nothing | only the empty key (`^$`) |
| `loincforge-ai` | nothing | `loincforge.events` | nothing | only the empty key (`^$`) |

The services declare nothing. A user allowed to declare an exchange could bind it into `loincforge.events` and
publish any routing key through it, so declaring stays with the broker.

There are no queues or routing keys yet: they come with the first message contract in `src/shared/contracts`. Until
then the topic permissions allow only the empty routing key, which no binding uses, so a message published today is
dropped. The pull request that adds a contract adds its queues, dead-letter queues and bindings here, opens each
user's read permission to its own queues and its topic write permission to its own routing keys.

## Passwords

The file holds none: each service user's `password_hash` is empty, so nobody can sign in with it as it is. Whoever
starts the broker fills in the hashes (RabbitMQ's salted SHA-256) and adds an administrator, since a new broker that
imports definitions creates no default user.

- Locally, the AppHost does this when it creates the container: it generates the password of the administrator
  `loincforge-admin` (`rabbitmq-password`, used only by its health check) and one per service user
  (`rabbitmq-core-password`, `rabbitmq-ai-password`), keeps them in its user secrets, and writes the completed file and
  the configuration into `/etc/rabbitmq/`. The completed file is never in the repository or in a host file outside
  Docker (no bind mount); the broker keeps the users, hashes included, in its data volume. The broker listens on a
  random host port, on the loopback interface only.
- The data volume keeps the users, so the passwords must not change once generated.

## Reset

1. Stop the AppHost.
2. `docker volume rm <the rabbitmq-data volume>` (`docker volume ls`; its name starts with `loincforge.apphost-`).
3. To also get new passwords: `dotnet user-secrets clear --project src/core/LoincForge.AppHost`. This clears every
   generated password, PostgreSQL's too, so delete the PostgreSQL volume as well (`deploy/postgres/README.md`).
4. Start the AppHost again.
