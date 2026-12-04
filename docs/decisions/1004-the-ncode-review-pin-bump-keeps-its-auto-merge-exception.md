# 1004. The NCode Review pin bump keeps its auto-merge exception

- **Status:** Accepted
- **Date:** 2026-12-04
- **Deciders:** @polewskm (maintainer)

## Context

`.github/workflows/code-review-auto-merge.yml`, which the template owns, turns on auto-merge for a Dependabot pull
request whose only change moves the `NCodeGroup/code-review` pin to a minor or patch release. It is the one exception to
[ADR-0006](project-template/0006-a-person-merges-every-pull-request.md), and `AGENTS.md`'s `## Conventions` accepts it.
[#24](https://github.com/NCodeGroup/Collections.Providers/issues/24) asks to confirm the exception or delete both.

## Decision

The workflow and the `AGENTS.md` bullet stay.

- The bump brings code a person already reviewed and merged in `NCodeGroup/code-review`.
- It merges only after the checks the default branch requires pass and, where the ruleset requires one, an approval
  ([ADR-0022](project-template/0022-ncode-reviews-approval-gates-the-merge.md),
  [ADR-0041](project-template/0041-ncode-review-reviews-and-approves-dependabots-pull-requests.md)).
- A major bump and every other pull request wait for a person.

## Options considered

- Delete the workflow and the bullet. Rejected: a template update restores the template-owned file, so the lasting off
  switch is `gh workflow disable code-review-auto-merge.yml`, and deleting adds a manual merge per pin bump for no
  review gained.
- Keep the exception (chosen).

## Consequences

- NCode Review pin bumps land without a maintainer's merge.
- Stopping it takes disabling the workflow and a record that supersedes this one.

## References

- [#47](https://github.com/NCodeGroup/Collections.Providers/issues/47),
  [#24](https://github.com/NCodeGroup/Collections.Providers/issues/24)
- [ADR-0006](project-template/0006-a-person-merges-every-pull-request.md),
  [ADR-0022](project-template/0022-ncode-reviews-approval-gates-the-merge.md),
  [ADR-0041](project-template/0041-ncode-review-reviews-and-approves-dependabots-pull-requests.md)
