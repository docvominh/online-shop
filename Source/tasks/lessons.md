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
