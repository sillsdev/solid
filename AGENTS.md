# Agent instructions for Solid

## Issue tracker

Solid's work is tracked in the GitHub issues of this repository: https://github.com/sillsdev/solid/issues

- A ticket id is the issue number. A branch for an issue is named `issue-<number>-<1-3 words>`,
  for example `issue-44-slow-record-display`, so the id is the number after `issue-`.
- Talk to the tracker with the `gh` CLI (`gh issue view <n> -R sillsdev/solid`,
  `gh issue comment <n> -R sillsdev/solid`). There is no tracker skill.
- A PR that fixes an issue says `Fixes #<number>` in its description, so GitHub links the PR to
  the issue and closes the issue when the PR merges.
