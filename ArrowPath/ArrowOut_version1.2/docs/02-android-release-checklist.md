# Android Release Checklist (Google Play)

## One-time setup
- Choose final **Package Name** (Application Identifier)
- Create and securely store **Keystore** (do not lose it)
- Decide monetization:
  - Ads only / Ads + remove-ads IAP / Premium
- Create **Privacy Policy** page (URL required for Play Console)

## Unity build settings (baseline)
- Platform: Android
- Build output: **Android App Bundle (AAB)**
- Confirm game runs in `Loading` → `Game`

## Ads (if enabled)
- Replace AdMob IDs (see `03-ads-and-consent.md`)
- Ensure consent/UMP is implemented before production
- Set ad frequency caps (interstitial timing) to avoid policy/user issues

## Play Console steps (high level)
- Create app → fill store listing draft
- Complete required forms:
  - App content / content rating
  - Target audience
  - Data safety
  - Ads declaration
- Upload AAB to **Internal testing**
- Test on real devices
- Promote to production when stable

