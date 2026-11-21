# Lessons

## Never commit; the user reviews and commits
- **Correction (2026-11-21):** I put "commit the checkout work, then commit the UI move" in a plan and ran both commits
  once the plan was approved. The user wants to review and commit every change manually.
- **Rule:** Never run `git commit` (or amend, merge, rebase, push) unless the user asks for that specific commit in their
  own message. Approving a plan that mentions a commit is not that request. Leave changes uncommitted, and use `git mv`
  for moves so the rename shows in the diff. When a plan needs the work split up, say what each commit should contain and
  let the user make it. Creating a branch is fine only when asked.
