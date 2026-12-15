# 360 video diagnostics

**Result: not diagnosed.** The MP4 files are git-ignored and were not available, so the reported
problems in experiences 04 and 06 are neither reproduced nor fixed, and 07 is not verified.

## What the code does

`Video360ExperienceController` plays a `VideoClip` into a RenderTexture shown by a `Skybox/Panoramic`
material set to **mono** (`_Layout = 0`), with audio on a 2D AudioSource.

## Things to check once the files are here

Sizes below come from the old README (Windows file properties), not from the files.

| Video | Reported size | Question |
|---|---|---|
| 02 Swiss Train | 3840x2160 | 16:9, not 2:1: is it really a full 360 picture? |
| 04 BBC | 3840x1920 | 2:1 as expected, so check codec and import errors |
| 05 Krusty Krab | 1920x1080, 578 kbps | low quality source; 16:9 |
| 06 Granny | 3840x2048 | not 2:1: check for stereo layout or borders |
| 07 Anitkabir | 3840x2048 | same question |

For each file, run:

```
ffprobe -hide_banner -show_streams -show_format video.mp4
```

and note codec, profile, size, frame rate and any spherical metadata. Also look at one frame:
a mono equirectangular picture is 2:1 with stretched poles; two stacked or side-by-side copies mean
a stereo layout that the material must be told about. A flat video cannot be turned into true 360.
Convert only copies, never the originals.
