# OpenSSF Best Practices Badge

NCode.LiveCollections is registered at [bestpractices.dev](https://www.bestpractices.dev/projects/17486) as project
17486, and a maintainer answers the criteria there, which is the source of truth; this page doesn't copy the answers.
It maps the criteria that need a document to the evidence this repository holds, so answering them needs no research.
[best-practices-criteria.md](best-practices-criteria.md), which the template keeps current, maps every criterion of the
three levels to the answer to expect and its evidence, and holds the prompt that registers the project.

## The Badge

```html
<a href="https://www.bestpractices.dev/projects/17486"><img alt="OpenSSF Best Practices"
  src="https://www.bestpractices.dev/projects/17486/badge"></a>
```

OpenSSF Scorecard's CII-Best-Practices check scores the badge level: in progress 2, passing 5, silver 7, gold 10
([ADR-0020](decisions/project-template/0020-github-projects-are-scored-by-openssf-scorecard.md)).

## Toward Silver

The silver criteria that need a document point to these:

| Criteria | Where |
| --- | --- |
| `governance` | [GOVERNANCE.md](../GOVERNANCE.md) |
| `roles_responsibilities` | [GOVERNANCE.md](../GOVERNANCE.md#roles), whose Who column names the maintainer |
| `code_of_conduct` | [CODE_OF_CONDUCT.md](../CODE_OF_CONDUCT.md) |
| `documentation_roadmap` | [ROADMAP.md](../ROADMAP.md) |
| `documentation_architecture` | [architecture.md](architecture.md) |
| `documentation_security`, `assurance_case`, `implement_secure_design` | [assurance-case.md](assurance-case.md) |
| Vulnerability response and credit | [SECURITY.md](../SECURITY.md) |
| Coding standards and their enforcement | [CONTRIBUTING.md](../CONTRIBUTING.md), `.editorconfig` and the analyzers in `./build/dod.ps1` |
| Test policy (`test_policy_mandated`) | [CONTRIBUTING.md](../CONTRIBUTING.md), which says that a change that adds or changes behavior adds or updates the automated tests that cover it |

## Where It Stands

As of 2026-12-04, [bestpractices.dev](https://www.bestpractices.dev/projects/17486) shows the **passing** badge for
project 17486, with passing at 100%, silver at 98% and gold at 61%
([projects/17486.json](https://www.bestpractices.dev/projects/17486.json)).

Silver isn't earned while these are Unmet:

- `access_continuity` (MUST): a second person who can administer the GitHub organization and the nuget.org packages.
- `bus_factor` (SHOULD): a bus factor of 2 or more, which the same second person gives.
- `dco` (SHOULD): unmet by choice while the contribution policy is `curated`.

Gold needs silver first, and isn't earned while these are Unmet:

- `bus_factor`, `two_person_review`, `contributors_unassociated` and `require_2FA` (MUSTs) and `secure_2FA` (SHOULD),
  which need people: a second maintainer, a significant contributor from another organization, and an owner who
  confirms the organization's two-factor settings.
- `security_review` (MUST): no security review is recorded yet
  ([assurance-case.md](assurance-case.md#security-reviews)).
- `small_tasks` (MUST): the project takes no outside code yet, so it offers no small tasks for new contributors.
- `license_per_file` (MUST): the C# source files carry the Apache license header but no `SPDX-License-Identifier` line.
- `hardened_site` (MUST): the documentation site, <https://livecollections.ncode.io/> on GitHub Pages, sends no
  hardening headers, and GitHub Pages doesn't let a project set them.

## Needs a Person

- `access_continuity` (silver MUST): a second owner of the GitHub organization and the nuget.org packages, as
  [GOVERNANCE.md](../GOVERNANCE.md#continuity) says. Silver can't be claimed until there is one.
- `bus_factor` (silver SHOULD, gold MUST): a bus factor of 2 or more, which the same second owner gives.
- `two_person_review` (gold MUST): a second maintainer.
- `contributors_unassociated` (gold MUST): two significant contributors from different organizations.
- `require_2FA` (gold MUST) and `secure_2FA` (gold SHOULD): the GitHub organization requires two-factor
  authentication and allows secure methods only, which only an owner can set and confirm; the site's answers stay
  Unmet until an owner does.
- `security_review` (gold MUST): a security review in the last five years, recorded in
  [assurance-case.md](assurance-case.md#security-reviews).
- `dco` (silver SHOULD): unmet by choice. The project asks for `Signed-off-by` only once its `contributions` answer is
  `open` ([ADR-0053](decisions/project-template/0053-an-open-repository-asks-outside-contributors-to-sign-off-their-commits.md)).

## Also Supported

OpenSSF Scorecard runs on every push to `main` and once a week (`.github/workflows/scorecard.yml`).
