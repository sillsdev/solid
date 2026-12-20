# Changelog

Each section is the release notes of one version of Solid. To release a version, add a section headed `## N.N.N`, then push a tag:

- `vN.N.N-beta.N` (for example `v1.2.0-beta.1`) builds the installer and publishes it at once as a pre-release.
- `vN.N.N` builds the installer and makes a draft release, which you check and publish on GitHub.

Either way, the release's notes are the section for N.N.N, followed by GitHub's list of the pull requests merged since the last release.

## 1.2.0

This version has all the changes since 1.0.1, the last version that was published.

- Records appear quickly on computers that have many writing systems installed. Solid used to read the whole shared writing system folder for every marker of every record it showed, so on a computer with a few hundred writing systems, each record took several seconds to appear, and opening a file spent half a minute building the marker list. You no longer need to move writing systems out of that folder to make Solid fast. ([#44](https://github.com/sillsdev/solid/issues/44), [#47](https://github.com/sillsdev/solid/pull/47))
- Records with thousands of fields appear quickly. A record of 10,000 fields used to take about 27 seconds to show and now takes about a quarter of a second. ([#48](https://github.com/sillsdev/solid/pull/48))
- Dialogs open on the same monitor as Solid's main window. ([#41](https://github.com/sillsdev/solid/pull/41))
- Solid now runs on .NET 8, and its installer includes the parts of .NET that Solid needs. ([#34](https://github.com/sillsdev/solid/pull/34), [#37](https://github.com/sillsdev/solid/pull/37), [#39](https://github.com/sillsdev/solid/pull/39))
