"""Portable startup evidence check with caller-supplied approved version and CRC."""


def verify_startup(raw, version, crc):
    if len(raw) > 32 * 2**20:
        raise ValueError("Oversize startup log")
    markers = [
        ("Loading [Outlands Headless Compatibility " + version + "]").encode(),
        b"Headless compatibility active:",
        b"Headless operator notice route active.",
        ("with GUID [outlands.headless-compat] and crc32 [" + str(crc) + "]").encode(),
        b"Plugins verified successfully",
        b"Connected to HeadlessWebSocket",
    ]
    if any(raw.count(marker) != 1 for marker in markers):
        raise ValueError("Missing, duplicate or mismatched startup marker")
    positions = [raw.index(marker) for marker in markers]
    if positions != sorted(positions):
        raise ValueError("Startup markers out of order")
    if b"You are trying to show error screen from non-main thread!" in raw:
        raise ValueError("Native threading error remains")
    notice = b"[HeadlessNotice]: Fika 2.3.9 terms notice for the headless operator."
    pending = b"No acknowledgement has been recorded."
    lines = [line for line in raw.splitlines() if notice in line]
    if len(lines) != 1 or not lines[0].startswith(b"[Warning") or pending not in lines[0]:
        raise ValueError("Pending operator warning absent or ambiguous")
    if raw.count(pending) != 1:
        raise ValueError("Acknowledgement evidence ambiguous")
    if not positions[2] < raw.index(notice) < positions[4]:
        raise ValueError("Notice outside startup registration")
    for marker in (b"Fika Headless suppresses localized UI text. Displaying the installed English notice.",
                   b"Welcome to Fika!"):
        if raw.count(marker) != 1:
            raise ValueError("English fallback notice absent or ambiguous")
    for line in raw.splitlines():
        if line.startswith((b"[Error", b"[Fatal")) and b"Outlands Headless Compatibility]" in line:
            raise ValueError("Compatibility startup exception")
