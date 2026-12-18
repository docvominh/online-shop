# Lessons

## Never commit; the user reviews and commits
- **Correction (2026-11-21):** I put "commit the checkout work, then commit the UI move" in a plan and ran both commits
  once the plan was approved. The user wants to review and commit every change manually.
- **Rule:** Never run `git commit` (or amend, merge, rebase, push) unless the user asks for that specific commit in their
  own message. Approving a plan that mentions a commit is not that request. Leave changes uncommitted, and use `git mv`
  for moves so the rename shows in the diff. When a plan needs the work split up, say what each commit should contain and
  let the user make it. Creating a branch is fine only when asked.

## Check each setup step before mutating calls against the dev database
- **Mistake (2026-11-21):** while verifying the order manager, a `$PG` command stored in a variable didn't run under zsh
  (no word splitting), so the "mark order Paid" setup silently failed and the following admin calls changed and hid a
  real dev order. I restored it from its sibling rows.
- **Rule:** use a shell function (`pg() { …; }`), not a command in a variable. Run and check the setup step on its own
  before any call that writes, and note the original values first so they can be restored exactly.

## Give each service's consumer of a shared event its own class name
- **Mistake (2026-11-25):** Product.Api and Order.Api both had a `StockChangedConsumer`. MassTransit's kebab-case
  formatter names the queue after the class, so both services bound one `stock-changed` queue and each got only some
  of the messages. Unit tests (one service at a time) couldn't see it; only the end-to-end run did.
- **Rule:** when a second service consumes an event, prefix the consumer with the service (`CatalogStockChangedConsumer`,
  `OrderStockChangedConsumer`) and check `rabbitmqctl list_queues name consumers` shows one consumer per queue. If a
  queue was created under the wrong name, delete it and its exchange, or it keeps collecting messages nobody reads.
- Also (again): `C="curl -sk"; $C ...` fails under zsh. Use a function, as in the dev-database lesson above.

## Check what an action really does before telling the user to use it for cleanup
- **Correction (2026-11-25):** I told the user to delete test order #1022 in Admin to clean it up. Delete only hid the
  order; the saga never heard, so its reserved stock (and its Stripe link) stayed. The user found it.
- **Rule:** before suggesting a UI action as cleanup or remediation, read its handler end to end and confirm it
  undoes what was done (reservations, payment sessions, messages). If it doesn't, say so and give the real way.

## Never change cloud infrastructure; the user applies it
- **Correction (2026-11-26):** asked to "create keyvault", I wrote the Bicep and also ran `az deployment group create`
  for local and prod, ran the seed script, wrote a secret with `az keyvault secret set` and called wrapkey/unwrapkey.
  The user wants to make every infrastructure change by hand, local dev included.
- **Rule:** write and validate templates and scripts (`az bicep build`, `lint`) only. Read-only `az` calls (`show`,
  `list`, name checks, `what-if`) are fine. Never run anything that creates, changes or deletes Azure resources,
  role assignments, secrets or keys, nor key operations against a vault. Hand the exact commands to the user instead.

## Open a new page in the running app, and re-test after formatting
- **Correction (2026-11-29):** I added the Store's laptop finder at `/laptops` and reported it done from specs and builds
  alone. The user went to `/laptop`, which the `**` catch-all sent home. I had also run prettier after the last spec run;
  it re-wrapped a template and broke a spec that nobody saw.
- **Rule:** when adding a page, try the URL people will actually type (singular/plural) against the dev server, and give
  close variants a `redirectTo`. Run the specs *after* the last formatting pass, never before it.

## Run a new seed script in a throwaway database before anything else
- **Mistake (2026-11-29):** a generated seed failed in DbUp with "syntax error at or near (". I guessed three times
  (semicolons and apostrophes in `--` comments) before running it with `psql`, which pointed straight at the real bug:
  a generated `-- unverified` comment placed before the row's comma, commenting the comma out.
- **Rule:** when a SQL script fails, run it with `psql -v ON_ERROR_STOP=1 --single-transaction` against a throwaway
  database on the local Postgres (create, run every script in order, drop) to get the exact line before changing
  anything. In generated SQL, put the separator before any trailing comment, and keep `;` out of comments: DbUp
  splits statements on it.
- Also: adding enum values that the seed writes (e.g. a new `ProductLine`) breaks any already-running API instance on
  read, so tell the user to restart it after seeding.

## Keep each verification step its own command
- **Mistake (2026-11-29):** one `&&` chain generated a seed, then grepped it via `$F`. The generator failed, `$F` was never
  set, and a later `grep` waited on stdin until the 5-minute timeout. Next attempt used `timeout`, which macOS lacks.
- **Rule:** run generate, inspect, check URLs and the database test as separate commands, quote variables, and give
  `docker exec -i` commands that don't read a script `< /dev/null`. Don't assume GNU tools on macOS.

## Run randomised spec suites more than once before calling them green
- **Mistake (2026-11-29):** I reported the Store specs passing from single runs. Jasmine runs tests in random order, and a
  `formatSize` test I had put inside the `LaptopsComponent` suite never created the `HttpTestingController` that the
  suite's `afterEach` verifies, so it failed whenever it ran first (about one run in three).
- **Rule:** keep pure-function tests out of suites whose `afterEach` needs setup they skip. After changing a spec file,
  run the suite two or three times, and read the failing test's name from a saved log, not a filtered stream.

## Check what a container keeps before recreating it
- **Mistake (2026-12-18):** RabbitMQ had started without its host ports (another project's container held them), so I
  recreated it as I had Postgres. The compose service had no `hostname`, and RabbitMQ keeps its queues under a folder
  named after the host, so the new container started with no queues. Inventory's outbox delivered its StockChanged
  messages before Order.Api had reconnected and re-declared its queue, and RabbitMQ dropped the 22 meant for Order.
- **Rule:** before recreating a stateful container, check where its state lives, not just that a volume is mounted
  (RabbitMQ: node name = hostname; compose now sets `hostname: rabbitmq`). Recreate a broker only with every outbox and
  queue empty, then confirm each API reconnected with a consumer on its queue, and compare every copy of the data
  (inventory vs product_db and order_db) before calling it fixed.
- Also: a container that started while its host port was taken runs with no port published. `docker restart` doesn't
  fix it; `docker compose up -d --force-recreate --no-deps <service>` does.
