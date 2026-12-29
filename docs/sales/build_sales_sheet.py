"""Build the five-page FrameGrabber sales sheet, in the style of the VideoTrimmer, WBTunes and WBDAW sales sheets.

The screenshots are docs/screenshots/*.png (the README's), showing frames from Tears of Steel,
(CC) Blender Foundation | mango.blender.org, CC BY 3.0. Rebuild with: python docs/sales/build_sales_sheet.py
"""
from pathlib import Path
import io
import math
from PIL import Image, ImageOps
from reportlab.pdfgen import canvas
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.colors import HexColor
from reportlab.lib.utils import ImageReader
import pymupdf

ROOT = Path(__file__).resolve().parents[2]
OUT = Path(__file__).resolve().parent
QA = OUT / 'preview'
QA.mkdir(exist_ok=True)
for name, file in [('Regular', 'segoeui.ttf'), ('Bold', 'segoeuib.ttf'), ('Light', 'segoeuil.ttf')]:
    pdfmetrics.registerFont(TTFont(name, str(Path('C:/Windows/Fonts') / file)))
W, H = 1000, 700
# Warm Butter suite palette; Butter is the app's default accent.
DARK = '#0D0F13'; WHITE = '#F2F4F8'; INK = '#14161A'; MUTED = '#A6AEBD'
BUTTER = '#F5C451'; PANEL = '#1A1C21'; GROUP = '#15171C'; RULE = '#2A2E36'; FRAME = '#4C525D'
ICON = ROOT / 'assets/FrameGrabber-icon.png'
SHOTS = {k: ROOT / 'docs/screenshots' / f'{k}.png' for k in ['hero', 'canal', 'shortcuts', 'settings']}
NAMES = ['Find', 'Queue', 'Keys & Look']
REPO_URL = 'https://github.com/dgoldwas/FrameGrabber'
DOWNLOAD_URL = REPO_URL + '/releases/latest'
CREDIT = 'Footage: Tears of Steel, (CC) Blender Foundation | mango.blender.org, CC BY 3.0.'
PAGE_COUNT = 5
PDF_PATH = OUT / 'FrameGrabber-Sales-Sheet.pdf'
pdf = canvas.Canvas(str(PDF_PATH), pagesize=(W, H), pageCompression=1)
pdf.setTitle('FrameGrabber | The exact frame you want, as a full-resolution PNG')
pdf.setAuthor('Warm Butter Design')
pdf.setSubject('Five-page product sales sheet: overview, three features and feature summary')


def rect(x, y, w, h, color, r=0):
    pdf.setFillColor(HexColor(color))
    if r: pdf.roundRect(x, H - y - h, w, h, r, fill=1, stroke=0)
    else: pdf.rect(x, H - y - h, w, h, fill=1, stroke=0)


def line(x, y, x2, y2, color, width=.7):
    pdf.setStrokeColor(HexColor(color)); pdf.setLineWidth(width)
    pdf.line(x, H - y, x2, H - y2)


def text(s, x, y, size=12, color=WHITE, font='Regular', maxw=None):
    assert maxw is None or pdfmetrics.stringWidth(s, font, size) <= maxw, s
    pdf.setFont(font, size); pdf.setFillColor(HexColor(color)); pdf.drawString(x, H - y - size, s)


def badge(label, x, y, diameter, accent):
    rect(x, y, diameter, diameter, accent, diameter / 2)
    pdf.setFont('Bold', 9); pdf.setFillColor(HexColor(INK))
    # Digits sit on the baseline with a cap height of about 0.7 em: center that box in the circle.
    pdf.drawCentredString(x + diameter / 2, H - y - diameter / 2 - 9 * .35, label)


def para(s, x, y, w, size=12, color=WHITE, font='Regular', leading=None):
    leading = leading or size * 1.5
    rows = []; row = ''
    for word in s.split():
        test = (row + ' ' + word).strip()
        if pdfmetrics.stringWidth(test, font, size) > w and row: rows.append(row); row = word
        else: row = test
    if row: rows.append(row)
    for i, row in enumerate(rows): text(row, x, y + i * leading, size, color, font)
    return y + len(rows) * leading


def shot(key, x, y, w, shadow=True, maxh=None):
    im = Image.open(SHOTS[key]).convert('RGB')
    h = w * im.height / im.width
    if maxh and h > maxh:
        neww = w * maxh / h
        x += (w - neww) / 2
        w, h = neww, maxh
    if shadow: rect(x + 5, y + 7, w, h, '#050608', 5)
    rect(x - 1, y - 1, w + 2, h + 2, FRAME, 3)
    # JPEG keeps the PDF small; at this size the screenshots stay sharp.
    data = io.BytesIO(); im.save(data, 'JPEG', quality=92, subsampling=0); data.seek(0)
    pdf.drawImage(ImageReader(data), x, H - y - h, width=w, height=h)
    return x, w, h


def header(label):
    pdf.drawImage(str(ICON), 40, H - 62, width=30, height=30, mask='auto')
    text('FrameGrabber', 75, 30, 22, WHITE, 'Bold')
    text('FULL-RESOLUTION STILLS FROM ANY VIDEO', 75 + pdfmetrics.stringWidth('FrameGrabber', 'Bold', 22) + 26, 40, 8.6, MUTED, 'Bold')
    tw = pdfmetrics.stringWidth(label, 'Bold', 9)
    text(label, W - 44 - tw, 40, 9, MUTED, 'Bold')
    line(44, 75, 956, 75, RULE)


def footer(page, label):
    line(44, 662, 956, 662, RULE)
    text('FRAMEGRABBER  /  PRODUCT OVERVIEW', 44, 676, 8, MUTED, 'Bold')
    text(label, 391, 676, 8, MUTED)
    text(f'{page:02d} / {PAGE_COUNT:02d}', 914, 675, 9, MUTED, 'Bold')


def backdrop():
    rect(0, 0, W, H, DARK)
    pdf.saveState()
    pdf.radialGradient(120, H + 40, 620, [HexColor('#2A2418'), HexColor(DARK)], extend=False)
    pdf.restoreState()
    pdf.saveState()
    pdf.radialGradient(W - 60, -60, 560, [HexColor('#171B24'), HexColor(DARK)], extend=False)
    pdf.restoreState()


def stack(x, y, w, h):
    """A faint stack of frames behind the cover shots, one lifted out: the app icon's "Lifted Frame"."""
    rect(x, y, w, h, GROUP)
    pdf.saveState()
    p = pdf.beginPath(); p.rect(x, H - y - h, w, h); pdf.clipPath(p, stroke=0, fill=0)
    pdf.setLineWidth(4)
    for i in range(7):
        fy = y + 22 + i * 66
        lifted = i == 3
        fx = x + (14 if lifted else 46)
        pdf.setStrokeColor(HexColor('#3A3527' if lifted else '#22252C'))
        pdf.setFillColor(HexColor('#1E1F22' if lifted else '#191B20'))
        pdf.roundRect(fx, H - fy - 52, 132, 52, 4, stroke=1, fill=1)
    pdf.restoreState()


# ---- 1. Cover --------------------------------------------------------------------------------------------------
backdrop()
stack(810, 76, 190, 474)
header('FIND IT. QUEUE IT. EXPORT IT.')
text('FIND  /  QUEUE  /  KEYS & LOOK', 44, 104, 9, BUTTER, 'Bold')
text('The exact', 44, 143, 49, WHITE, 'Light')
text('frame you want.', 44, 199, 49, WHITE, 'Bold', maxw=380)
text('Full resolution.', 44, 266, 49, WHITE, 'Light', maxw=380)
text('In seconds.', 44, 322, 49, BUTTER, 'Bold')
para('Drop in a video, land on the exact frame and save a native-resolution PNG named after its timecode.',
     44, 406, 345, 16, WHITE, leading=24)
para('For editors pulling reference frames, creators making thumbnails and archivists cataloging footage. No editing suite needed.',
     44, 497, 340, 11.5, MUTED)
shot('hero', 431, 130, 520, maxh=320)
shot('canal', 566, 329, 370, maxh=210)
text('THE REAL APP. FOOTAGE: TEARS OF STEEL, CC BY 3.0 BLENDER FOUNDATION.', 435, 555, 8.5, MUTED, 'Bold')
tile = (912 - 12 * (len(NAMES) - 1)) / len(NAMES)
for i, name in enumerate(NAMES):
    x = 44 + i * (tile + 12)
    rect(x, 585, tile, 59, PANEL, 4)
    text(f'0{i + 1}', x + 12, 592, 9, BUTTER, 'Bold')
    text(name, x + 12, 611, 12, WHITE, 'Bold')
    line(x + 12, 639, x + tile - 12, 639, BUTTER if i == 0 else FRAME, 1.5)
footer(1, 'Free and open source. FFmpeg included. Windows 10 and 11.')
pdf.showPage()


def section(page, key, index, title, headline, sub, features, caption, ribbon, verb):
    backdrop()
    header(f'0{index + 1}  /  {title.upper()}')
    text(f'0{index + 1}', 874, 92, 71, '#24272E', 'Light')
    text(title.upper(), 44, 99, 10, BUTTER, 'Bold')
    text(headline, 44, 122, 39, WHITE, 'Bold', maxw=820)
    para(sub, 44, 179, 802, 13, MUTED, leading=19)
    if isinstance(key, tuple):
        # Two dialogs side by side, sharing one height and the 666pt column.
        sizes = [Image.open(SHOTS[k]).size for k in key]
        gap = 16; h = (666 - gap) / sum(w / hh for w, hh in sizes)
        x = 44
        for k, (w, hh) in zip(key, sizes):
            shot(k, x, 234 + (366 - h) / 2, h * w / hh)
            x += h * w / hh + gap
    else:
        shot(key, 44, 234, 666, maxh=366)
    text(caption, 44, 613, 9, MUTED, maxw=912)
    x = 744; y = 234
    for n, (heading, body) in enumerate(features):
        badge(str(n + 1), x, y + 3, 21, BUTTER)
        text(heading, x + 32, y, 14.1, WHITE, 'Bold', maxw=180)
        end = para(body, x, y + 34, 210, 11.5, MUTED, leading=17)
        assert end <= 610, heading
        y = max(y + 117, end + 21)
    rect(44, 627, 912, 23, PANEL, 3)
    rect(44, 627, 3, 23, BUTTER)
    text(ribbon, 57, 631, 10.1, WHITE, 'Bold', maxw=890)
    footer(page, title + '  /  ' + verb)
    pdf.showPage()


section(2, 'hero', 0, 'Find', 'Land on the exact frame.',
        'Step one source frame at a time, jump by seconds or chapters, or type a timecode. The preview is the frame you get.',
        [('Frame by frame', 'Arrow keys step one frame. Shift jumps a second, Ctrl five. Or click anywhere on the timeline.'),
         ('Straight to a timecode', 'Type 00:07:56.18 or 476.7 and press Enter, or skip chapters with Page Up and Page Down.'),
         ('HDR that looks right', 'HDR10, HLG and Dolby Vision are detected and tone-mapped to SDR for the preview and PNG.')],
        'Find / a 1080p Tears of Steel frame in The Battle, with chapter ticks and queued frames on the timeline.',
        'FULL RESOLUTION  /  Every PNG is rendered by FFmpeg at the source\u2019s native size, never a scaled screen capture.', 'Seek')

section(3, 'canal', 1, 'Queue', 'A whole shot list at once.',
        'Queue every frame you need, check any of them again, then export them all with one click.',
        [('Queue as you go', 'Ctrl+Enter adds the current frame, with a thumbnail, its chapter and a mark on the timeline.'),
         ('Review and adjust', 'Preview a queued frame, edit its timecode or remove it. Ctrl+Z undoes any change.'),
         ('Export or save', 'Export all writes every PNG at once. Save the queue and reopen it later to pick up where you left off.')],
        'Queue / eight frames across five chapters, with the fourth shown in the preview.',
        'NAMED BY TIMECODE  /  Files are saved like scene-00-01-23.11.png, so every still maps back to its frame.', 'Collect')

section(4, ('shortcuts', 'settings'), 2, 'Keys & Look', 'Fast to use. At home on Windows.',
        'Nearly every command has a shortcut, and F1 opens the guide. A glass interface in light or dark, with seven accents.',
        [('Keys for everything', 'Ctrl+E exports this frame and Ctrl+Shift+E the whole queue. The menus show each shortcut.'),
         ('Straight to the clipboard', 'Ctrl+C copies the full-resolution frame to paste into Slack, Docs or Photoshop.'),
         ('Make it yours', 'Pick System, Light or Dark, one of seven accents and a default export folder in Settings.')],
        'Keys & Look / the shortcuts sheet (from the Help menu) and Settings (Ctrl+,), both real dialogs from the app.',
        'A TINT FROM THE FILM  /  The window takes a faint color from the frame you\u2019re on.', 'Style')

# ---- 5. Features and download ---------------------------------------------------------------------------------
backdrop()
header('AT A GLANCE  /  FEATURES & DOWNLOAD')
text('FULL-RESOLUTION STILLS', 44, 99, 10, BUTTER, 'Bold')
text('Every frame. All the essentials.', 44, 122, 39, WHITE, 'Bold', maxw=820)
para('Drop a video in, find the frame, press Export PNG. MKV, MP4, MOV, WebM, AVI, M4V, transport streams and more.',
     44, 179, 880, 13, MUTED, leading=19)
summary = [
    ('Frame-accurate', 'Step single frames, jump 1 or 5 seconds, skip chapters, click the timeline or type a timecode.'),
    ('Native-resolution PNGs', 'Rendered by FFmpeg at the source\u2019s own size, 1080p, 4K or more, named after the timecode.'),
    ('HDR to SDR', 'HDR10, HLG, BT.2020 and Dolby Vision detected and tone-mapped to SDR BT.709.'),
    ('Frame queue', 'Thumbnails, chapters and timeline marks; edit, undo and redo, then export the whole list.'),
    ('Saved queues', 'Save a queue as JSON with its source video and reopen it later to export again.'),
    ('Clipboard', 'Copy the full-resolution frame with Ctrl+C, or its timecode with Ctrl+Shift+C.'),
    ('Video details', 'Resolution, codec, pixel format, color depth, color space, transfer and primaries.'),
    ('Free and open source', 'MIT licensed, with FFmpeg included and one-click updates from GitHub releases.'),
]
for i, (heading, body) in enumerate(summary):
    x = 44 + (i % 2) * 466; y = 222 + (i // 2) * 89
    rect(x, y, 446, 78, PANEL, 5)
    rect(x, y + 13, 3, 51, BUTTER, 1)
    text(heading, x + 17, y + 10, 14, WHITE, 'Bold')
    bottom = para(body, x + 17, y + 34, 411, 11, MUTED, leading=15)
    assert bottom <= y + 76, heading
rect(44, 591, 912, 59, '#3E3829', 4)
text('DOWNLOAD FOR WINDOWS', 60, 600, 9, BUTTER, 'Bold')
text('github.com/dgoldwas/FrameGrabber', 60, 617, 16, WHITE, 'Bold')
pdf.linkURL(DOWNLOAD_URL, (60, H - 641, 420, H - 615), relative=0, thickness=0)
para('Free. One installer for Windows 10 and 11, with FFmpeg included. ' + CREDIT,
     555, 600, 385, 10, MUTED, leading=14)
footer(5, 'Features & download  /  FrameGrabber')
pdf.showPage()
pdf.save()

# Render every page for a visual check; the PDF's text stays selectable.
doc = pymupdf.open(PDF_PATH)
assert len(doc) == PAGE_COUNT
thumbs = []
for i, p in enumerate(doc):
    assert len(p.get_text()) > 300
    pix = p.get_pixmap(matrix=pymupdf.Matrix(1.5, 1.5), alpha=False)
    pix.save(QA / f'page-{i + 1}.png')
    thumbs.append(ImageOps.contain(Image.open(QA / f'page-{i + 1}.png').convert('RGB'), (700, 490)))
montage = Image.new('RGB', (1420, 10 + math.ceil(len(thumbs) / 2) * 500), '#697274')
for i, im in enumerate(thumbs): montage.paste(im, (10 + (i % 2) * 710, 10 + (i // 2) * 500))
montage.save(QA / 'all-pages.jpg', quality=95)
print(f'Created {len(doc)} pages: {PDF_PATH}')
