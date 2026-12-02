# FrameGrabber sales sheet

`FrameGrabber-Sales-Sheet.pdf` is a five-page landscape brochure in the same Warm Butter design as the VideoTrimmer, WBFonts, WBMail, WBTunes and WBDAW sales sheets: the `#0D0F13` base with a soft warm backdrop, a Butter `#F5C451` accent, framed screenshots, butter-edged ribbons and the FrameGrabber icon in each page header. The cover's side panel is a faint stack of frames with one lifted out, after the "Lifted Frame" icon. The text is selectable and the fonts are embedded. Page 1 introduces the product. Pages 2-4 cover Find, Queue, and Keys & Look. Page 5 summarizes the features and links to the latest release.

Rebuild on Windows with `python docs/sales/build_sales_sheet.py` (ReportLab, Pillow and PyMuPDF; Segoe UI fonts). The script also renders every page into `preview/` for checking.

## The screenshots

The sheet uses the README's screenshots in `docs/screenshots/` (dark theme, Butter accent), unaltered and scaled to fit. They show frames from [*Tears of Steel*](https://mango.blender.org/), (CC) Blender Foundation | mango.blender.org, licensed under [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/), with chapter markers added; the credit appears on the cover and the last page.

The feature copy was checked against `README.md` and the shortcuts sheet. The sheet makes no price, speed or availability promise beyond "free" and the MIT License.
