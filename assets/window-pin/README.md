# Window Pin Art

Original 16x16 pixel pushpin, with a beveled grayscale frame and a brown/gold active
state. Six PNGs cover unpinned/pinned and normal/hover/pressed states. No font glyphs
or external image/runtime dependency are required.

The authoritative bitmap is `src/ShiftToolbox/PinButtonArt.cs`. Runtime builds the
sprites from that table using public Unity texture APIs; no disk access, code
generation, resource reflection or additional capability is used. Textures use
point filtering and are released on reset/disable.

Regenerate the review PNGs with `scripts/ExportPinArt.ps1`. Container/machine pin
buttons inherit the native close button's dimensions and sit two UI units to its
left, or before existing header controls if necessary. The tablet keeps a compact
left-of-name button, separate from its pin badge.
