<!-- omit in toc -->
# Contributing to Vogen

First off, thanks for taking the time to contribute! ❤️

All types of contributions are encouraged and valued. See the [Table of Contents](#table-of-contents) for different ways to help and details about how this project handles them. Please make sure to read the relevant section before making your contribution. It will make it a lot easier for us maintainers and smooth out the experience for all involved. The community looks forward to your contributions. 🎉

> And if you like the project, but just don't have time to contribute, that's fine. There are other easy ways to support the project and show your appreciation, which we would also be very happy about:
> - Star the project
> - Tweet about it
> - Refer this project in your project's readme
> - Mention the project at local meetups and tell your friends/colleagues

<!-- omit in toc -->
## Table of Contents

- [Code of Conduct](#code-of-conduct)
- [I Have a Question](#i-have-a-question)
- [I Want To Contribute](#i-want-to-contribute)
  - [AI-Assisted Contributions](#ai-assisted-contributions)
  - [Reporting Bugs](#reporting-bugs)
  - [Suggesting Enhancements](#suggesting-enhancements)
  - [Your First Code Contribution](#your-first-code-contribution)
  - [Improving The Documentation](#improving-the-documentation)


## Code of Conduct

This project and everyone participating in it is governed by the
[Vogen Code of Conduct](CODE_OF_CONDUCT.md).
By participating, you are expected to uphold this code. Please report unacceptable behavior
to <steve@dunnhq.com>.


## I Have a Question

> If you want to ask a question, we assume that you have read the available [Documentation](https://stevedunn.github.io/Vogen/vogen.html).

Before you ask a question, it is best to search for existing [Issues](https://github.com/SteveDunn/Vogen/issues) that might help you. In case you have found a suitable issue and still need clarification, you can write your question in this issue. It is also advisable to search the internet for answers first.

If you then still feel the need to ask a question and need clarification, we recommend the following:

- Open an [Issue](https://github.com/SteveDunn/Vogen/issues/new).
- Provide as much context as you can about what you're running into.
- Provide project and platform versions (.NET SDK, target framework, IDE, etc.), depending on what seems relevant.

We will then take care of the issue as soon as possible.

<!--
You might want to create a separate issue tag for questions and include it in this description. People should then tag their issues accordingly.

Depending on how large the project is, you may want to outsource the questioning, e.g. to Stack Overflow or Gitter. You may add additional contact and information possibilities:
- IRC
- Slack
- Gitter
- Stack Overflow tag
- Blog
- FAQ
- Roadmap
- E-Mail List
- Forum
-->

## I Want To Contribute

> ### Licensing Notice <!-- omit in toc -->
> By contributing to this project, you confirm that you have the right to submit the contribution and that it may be provided under the project's [Apache License 2.0](LICENSE) (without introducing third-party code under incompatible licenses). Contributions prepared with the help of AI tools are welcome — see [AI-Assisted Contributions](#ai-assisted-contributions) below.

### AI-Assisted Contributions

AI coding assistants and tools (such as GitHub Copilot, Claude, ChatGPT, etc.) are welcome for helping with issue analysis, bug fixes, tests, and documentation. This repository includes [`.github/copilot-instructions.md`](.github/copilot-instructions.md) to help AI tools understand Vogen's architecture, conventions, and test workflows.

When submitting an AI-assisted pull request or analysis, we ask that you follow a few practical expectations:

- **You own the contribution**: You remain responsible for every change you submit. Review and understand the diff, make sure it addresses the root cause cleanly, and be prepared to answer questions or iterate during code review.
- **Verify locally**: Build the solution and run the relevant tests (unit, analyzer, snapshot, and/or consumer tests as appropriate) yourself before opening a PR. Please do not submit unreviewed or untested AI-generated output.
- **Keep changes focused**: Review AI-generated diffs to remove unrelated refactors, noisy comments, or speculative changes that aren't needed for the issue.
- **Be transparent**: If AI tools were used substantially to investigate the issue or draft the PR, a brief note in the PR description (for example, what was AI-assisted and how you verified it) is appreciated. There is no stigma — it simply helps maintainers review effectively.
- **Respect licensing**: Ensure your submission does not reproduce copyrighted third-party code under licenses incompatible with this project's [Apache License 2.0](LICENSE).

### Reporting Bugs

<!-- omit in toc -->
#### Before Submitting a Bug Report

A good bug report shouldn't leave others needing to chase you up for more information. Therefore, we ask you to investigate carefully, collect information and describe the issue in detail in your report. Please complete the following steps in advance to help us fix any potential bug as fast as possible.

- Make sure that you are using the latest version.
- Determine if your bug is really a bug and not an error on your side e.g. using incompatible environment components/versions (Make sure that you have read the [documentation](https://stevedunn.github.io/Vogen/vogen.html). If you are looking for support, you might want to check [this section](#i-have-a-question)).
- To see if other users have experienced (and potentially already solved) the same issue you are having, check if there is not already a bug report existing for your bug or error in the [bug tracker](https://github.com/SteveDunn/Vogen/issues?q=label%3Abug).
- Also make sure to search the internet (including Stack Overflow) to see if users outside of the GitHub community have discussed the issue.
- Collect information about the bug:
  - Stack trace (Traceback)
  - OS, Platform and Version (Windows, Linux, macOS, x86, ARM)
  - Version of the interpreter, compiler, SDK, runtime environment, package manager, depending on what seems relevant.
  - Possibly your input and the output
  - Can you reliably reproduce the issue? And can you also reproduce it with older versions?

<!-- omit in toc -->
#### How Do I Submit a Good Bug Report?

> You must never report security related issues, vulnerabilities or bugs including sensitive information to the issue tracker, or elsewhere in public. Instead sensitive bugs must be sent by email to <steve@dunnhq.com>.
<!-- You may add a PGP key to allow the messages to be sent encrypted as well. -->

We use GitHub issues to track bugs and errors. If you run into an issue with the project:

- Open an [Issue](https://github.com/SteveDunn/Vogen/issues/new). (Since we can't be sure at this point whether it is a bug or not, we ask you not to talk about a bug yet and not to label the issue.)
- Explain the behavior you would expect and the actual behavior.
- Please provide as much context as possible and describe the *reproduction steps* that someone else can follow to recreate the issue on their own. This usually includes your code. For good bug reports you should isolate the problem and create a reduced test case.
- Provide the information you collected in the previous section.

Once it's filed:

- The project team will label the issue accordingly.
- A team member will try to reproduce the issue with your provided steps. If there are no reproduction steps or no obvious way to reproduce the issue, the team will ask you for those steps and mark the issue as `needs-repro`. Bugs with the `needs-repro` tag will not be addressed until they are reproduced.
- If the team is able to reproduce the issue, it will be marked `needs-fix`, as well as possibly other tags (such as `critical`), and the issue will be left to be [implemented by someone](#your-first-code-contribution).

<!-- You might want to create an issue template for bugs and errors that can be used as a guide and that defines the structure of the information to be included. If you do so, reference it here in the description. -->


### Suggesting Enhancements

This section guides you through submitting an enhancement suggestion for Vogen, **including completely new features and minor improvements to existing functionality**. Following these guidelines will help maintainers and the community to understand your suggestion and find related suggestions.

<!-- omit in toc -->
#### Before Submitting an Enhancement

- Make sure that you are using the latest version.
- Read the [documentation](https://stevedunn.github.io/Vogen/vogen.html) carefully and find out if the functionality is already covered, maybe by an individual configuration.
- Perform a [search](https://github.com/SteveDunn/Vogen/issues) to see if the enhancement has already been suggested. If it has, add a comment to the existing issue instead of opening a new one.
- Find out whether your idea fits with the scope and aims of the project. It's up to you to make a strong case to convince the project's developers of the merits of this feature. Keep in mind that we want features that will be useful to the majority of our users and not just a small subset. If you're just targeting a minority of users, consider writing an add-on/plugin library.

<!-- omit in toc -->
#### How Do I Submit a Good Enhancement Suggestion?

Enhancement suggestions are tracked as [GitHub issues](https://github.com/SteveDunn/Vogen/issues).

- Use a **clear and descriptive title** for the issue to identify the suggestion.
- Provide a **step-by-step description of the suggested enhancement** in as many details as possible.
- **Describe the current behavior** and **explain which behavior you expected to see instead** and why. At this point you can also tell which alternatives do not work for you.
- Include **code examples** demonstrating the desired API or generated code where helpful.
- **Explain why this enhancement would be useful** to most Vogen users. You may also want to point out the other projects that solved it better and which could serve as inspiration.

<!-- You might want to create an issue template for enhancement suggestions that can be used as a guide and that defines the structure of the information to be included. If you do so, reference it here in the description. -->

### Your First Code Contribution

All contributions, however small, are valued! If you want to make a small change, feel free to go ahead and raise a pull request directly. For larger changes:

1. Check the [Issues](https://github.com/SteveDunn/Vogen/issues) page to see what needs to be implemented or fixed.
2. Open an issue or comment on an existing one describing what you plan to contribute.
3. Follow the coding guidelines below and raise a pull request linking to the issue.

<!-- omit in toc -->
#### Coding Guidelines

- Projects use `.editorconfig` and treat warnings as errors. Please fix all warnings in any code you submit.
- Include unit, analyzer, snapshot, and/or consumer tests for any code you write or change.

<!-- omit in toc -->
#### Navigating the Codebase and Running Tests

Load `Vogen.sln`. The main types are in the `src/Vogen/Generators` folder. From there you can follow backwards to see how the items that need generating are built up. See [the detailed contributing guide](docs/site/Writerside/topics/how-to/Contributing.md) and [`.github/copilot-instructions.md`](.github/copilot-instructions.md) for a walkthrough of the project layout and build scripts (`Build.ps1` and `RunSnapshots.ps1`).

Regarding tests: the main tests are `SnapshotTests` and `AnalyzerTests`. These generate small C# programs in memory. `SnapshotTests` verify that the output is as expected. `AnalyzerTests` verify that there are/are not build errors and that any code fixers spot and fix the code correctly.

`SnapshotTests` and `AnalyzerTests`, by default, run a subset of permutations so that they run quicker; e.g. they generate classes and structs, but not `readonly record struct`. They also generate and test a subset of types and conversions, e.g. they'll test `int` and `string`, but not `float`, `guid` etc.
The other mode, 'thorough', tests many more scenarios/types/conversions, e.g. it'll test record struct with any number of combinations of underlying types and conversions. These take a long time to run. To run them, pass `-p Thorough=true` to `dotnet build`/`dotnet test` (or run `.\RunSnapshots.ps1`). Thorough mode is used during the CI build.

### Improving The Documentation
Documentation lives under [`docs/site/Writerside/topics/`](docs/site/Writerside/topics/) and is published to [https://stevedunn.github.io/Vogen/](https://stevedunn.github.io/Vogen/vogen.html). Improvements, examples, and fixes are always very welcome!

<!-- omit in toc -->
## Attribution
This guide is based on the **contributing-gen**. [Make your own](https://github.com/bttger/contributing-gen)!
