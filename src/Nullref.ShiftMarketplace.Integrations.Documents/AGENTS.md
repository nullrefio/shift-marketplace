# AGENTS.md

## What this is

Turns a report into a PDF file behind `IPdfRenderer`. Used by the monthly business review.

## Conventions

- **`SimulatedPdfRenderer` is a stub** (`PDF-RENDER`, listed in `docs/stubs.md`). It writes a valid PDF 1.4 by hand: A4, Helvetica, wrapped text, a bold heading style and page numbers. It does not match the printable page.
- To replace it: add a renderer that prints the report page with headless Chromium, move `[ScopedLifetime]` to it, and delete the simulated one. Callers depend on `IPdfRenderer` only.
- Text is Latin-1; other characters become `?`. The renderer never throws on content.
- The assembly is added to the installer lists in `WebsiteApi/Startup/ApiServiceExtensions.cs`, `Services.Core.Tests/ServiceHarness.cs` and `MockData/MockDataHost.cs`.

## Known gaps / verification status

- Built in step 27. No screenshot parity with the web page until the Chromium renderer exists.
