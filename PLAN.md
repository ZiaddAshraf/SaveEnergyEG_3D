# PLAN.md — Implementation Plan

## Phase 1: Core Gameplay, Camera & Physics Fixes
1. Upgrade `PlayerController.cs`:
   - Clean up `nearbyAppliances` against null/destroyed entries.
   - Add idle breathing, sprint lean-forward, and stun visual flash.
2. Upgrade `RoboVacHazard.cs`:
   - Add smooth Y-axis rotation toward movement direction and subtle LED pulse.

## Phase 2: 3D Visuals, Camera & VFX Juice
1. Upgrade `RoomAtmosphere.cs`:
   - Add subtle damped camera follow (clamped to room bounds) + additive camera shake.
   - Enhance eco-sparkle bursts and target ring pulse.

## Phase 3: Verification & Build
1. Run Unity batchmode compile + `ProjectAudit.RunFullAudit()` + all level verification tests.
2. Build standalone executable `D:\SaveEnergyEG_3D_Build\Save Energy EG.exe`.
