# Ads & Consent

## What the template documents
The included `Document.pdf` describes AdMob integration and where to place IDs.

### AdsControl script (central IDs)
- Scene: **`Game`**
- Hierarchy: `GameManager → AdsControl`
- Fields shown in Inspector:
  - `Android_App_ID`, `IOS_App_ID`
  - `Android_Banner_Key`, `IOS_Banner_Key`
  - `Android_Interstitial_Key`, `IOS_Interstitial_Key`
  - `Android_RW_Key`, `IOS_RW_Key` (rewarded)

### Google Mobile Ads Settings (also needs App IDs)
- Menu path:
  - `Assets → Google Mobile Ads → Settings`
- Enter App IDs for Android and iOS there as well.

## Our release rules
- **Never ship with sample/seller IDs**: replace with *your* AdMob App ID + Ad Unit IDs.
- **Use test ads during development** (safe and expected).

## Consent/UMP (important for Play + AdMob)
The template docs do not mention UMP consent. Before production release, verify:
- whether UMP is included already
- if not, add a consent flow (EEA/UK) before requesting ads

We'll confirm this once we audit the AdsControl initialization flow in code.

