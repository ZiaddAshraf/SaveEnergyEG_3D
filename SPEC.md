# SPEC.md — Save Energy EG 3D: Polish, Bug Fixes & Gameplay Overhaul

## Goal
Significantly improve the feel, visual quality, responsiveness, and reliability of **Save Energy EG 3D** across all 3 levels (`Level1_LivingRoom`, `Level2_Kitchen`, `Level3_Bedroom`) and menus, while fixing any latent bugs in physics, targeting, camera, and UI.

## Key Requirements & Acceptance Criteria
1. **Dynamic 3D Camera & Shake (`RoomAtmosphere.cs`)**:
   - Subtle, damped camera follow tracking the player's XZ position (clamped to safe diorama bounds) so the 3D room feels alive.
   - Camera micro-shake on appliance toggle, combo, and RoboVac bump must compose additively with the dynamic camera position without drift.
2. **Responsive Player & Targeting (`PlayerController.cs`)**:
   - Robust appliance targeting: null-safe `nearbyAppliances` cleanup + `InteractionRange` distance check.
   - Juicy 3D character feedback: idle breathing, sprint forward lean, interaction squash-and-stretch, and visual stun flash when hit by RoboVac.
3. **3D Hazard & Appliance Polish (`RoboVacHazard.cs`, `EnergyAppliance.cs`)**:
   - `RoboVacHazard` smoothly rotates toward its travel direction, pulses its LED ring, and bobs subtly.
   - `EnergyAppliance` provides crisp scale-bounce, light/emissive transition, and floating world-space feedback.
4. **Zero Regressions & Full Verification**:
   - All existing verification suites (`ProjectAudit.RunFullAudit()`, `PlayModeGameplayVerifier`, `KitchenVerificationTest`, `BedroomVerificationTest`, `Phase10VerificationTest`) must pass 100% with 0 console errors.
   - Standalone Windows x86_64 build (`D:\SaveEnergyEG_3D_Build\Save Energy EG.exe`) must succeed with 0 errors.
