# Product Plan (working doc)

## Goal
Ship ArrowOut (Android first) to Google Play with a clean reskin, stable gameplay, and compliant ads.

## Platforms
- **Android** (Windows build machine)
- **iOS later** (macOS + Xcode on MacBook)

## Tech baseline
- Unity: 2022.3.62f3 (project originally 2022.3.62f2)
- Scenes in project: `Assets/Scenes/Loading.unity`, `Assets/Scenes/Game.unity`
- Levels: JSON in `Assets/Resources/JsonLevels/` (edited via **Tool → Level Editor**)
- Ads config: `GameManager → AdsControl` (in `Game` scene)

## Milestones
1. **Project boots cleanly** (no errors; warnings acceptable)
2. **Reskin v1** (sprites + basic UI polish)
3. **Tune gameplay** (difficulty, hints, UX)
4. **Ads + consent** (IDs replaced + UMP confirmed/added)
5. **First Play Console upload** (Internal testing)
6. **Production release**

## Open questions
- Is UMP consent already included? If not, we add it.
- What is the interstitial frequency and where is it controlled?

