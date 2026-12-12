# Golden data

Expected results recorded from MovieViewerCore's own MovieUtilities code (the `TransferSelectionTest` build of December 7, 2026), so the rewrite is held to the original behavior. MovieViewerCore was not modified; a throwaway harness called its private methods through reflection.

| File | Recorded from | Inputs |
| --- | --- | --- |
| `folder-parsing.jsonl.gz` | `MovieUtilities.ParseTitleYearVideoTypeAndCodec` | Every `MovieFile.folder` (year parsing on) and `TVShowFile.folder` (year parsing off) in the December 10, 2026 production backup, plus synthetic edge cases in both modes. One JSON object per line: the result, or the exception type and message. |
| `nfo-imdb-links.json` | `MovieUtilities.TryGetIMDBLink` | Synthetic `.nfo` file sets covering both link formats and the edge cases. |

RipTypes used: `DSR; PDTV; HDTV; WEBRip; DVDRip; BDRip; LDRip; VHSRip; HDDVD; BluRay` (MovieViewerCore's App.config). Recorded under the en-US culture.
