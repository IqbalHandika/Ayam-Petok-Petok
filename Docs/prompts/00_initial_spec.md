# Arsip Dokumen Konteks Awal (Baseline Spec) — Cluckosseum

- **Tanggal Kunci Baseline:** 30 November 2026
- **Mahasiswa:** Muhamad Iqbal Handika Rahmatulloh (NRP 5223600084 — 11 GT-C)
- **Mata Kuliah:** Workshop Kecerdasan Buatan Generatif untuk Game (PENS)

---

## Bagian A: Mini Game Design Document (Ideasi Awal — Gemini Web)

# Mini Game Design Document: Cluckosseum

## 1. Executive Summary

- **Genre:** 3D Arena Fighter, Gladiator, Action Comedy.
- **Target Audiens:** Gamer Steam kasual/party, fans *Gang Beasts* & *TABS* (13–28 thn).
- **High Concept:** 3D arena fighter gladiator fisika ragdoll; ayam kampung lawan ksatria panci & robot dapur.
- **Unique Selling Point (USP):** *Wing-Boost Ragdoll* — kepakan sayap atur gravitasi + pantul dinding ciptakan *air-combo* slapstick; efek hit bulu & tepung (nol darah/gore).

## 2. Gameplay & Mechanics

- **Core Loop:** Bertarung & pancing musuh ke hazard → kumpul Rage, Koin Jagung, & Crowd Hype → rakit zirah dapur di Forge → hadapi ronde makin sulit → kalahkan Boss.
- **Player Verbs Utama:** Patuk, Kepak (Dodge), Terjang Taji, Kokok (Rage), Pancing, Dorong, Kumpul, Rakit.
- **Rincian Mekanik:**
  - **Wing-Boost Combat & Bawk-Rage:** Kepak & terjang kuras Stamina (regen cepat di tanah). Hit picu ragdoll + bulu/tepung. Patuk presisi = Parry (stun 1.5 dtk, Rage +25%). Rage 100% → *Bawk-Rage* (8 dtk: kebal knockback, dorongan 2x, Stamina 0).
  - **Kitchen Hazard & Feather-Forge:** Hazard aktif (wajan mental, minyak licin, kipas, api) beri damage bonus + efek komedi. KO gaya unik naikkan *Crowd Hype* → penonton lempar Koin Jagung & heal (gandum). Zirah ubah stat & bobot (Helm Panci: +Def/-Speed; Taji Garpu: +Knockback; Sayap Spatula: +durasi terbang) & bisa lepas real-time saat kena hit berat.
- **Win / Lose Condition:**
  - **Win:** KO semua lawan tiap ronde → kalahkan Kaisar Kalkun → bebas dari ancaman jadi opor.
  - **Lose:** HP Jago 0 → masuk panci (Game Over / ulang ronde).

## 3. World & Entities

- **Latar Belakang Cerita:** Ayam kampung diculik kaisar kuliner → wajib menang turnamen gladiator dapur agar tak jadi opor.
- **Profil Entitas & Karakter:**
  - **Jago (Protagonis):** Ayam Gladiator Pemula | HP 100, Stam 80, Speed Tinggi | Kepakan Turbo (dash udara) & patukan cepat.
  - **Mbah Bawk (NPC Pelatih/Pedagang):** Pandai Besi Dapur | HP ∞, Stok Zirah Tinggi, Diskon Hype maks 30% | Rakit zirah via Koin Jagung → buka jurus parry & ubah bobot ayam.
  - **Kaisar Kalkun (Boss Champion):** Juara Cluckosseum | HP 500, Stam 150, Bobot Sangat Berat | Hantaman Wajan Raksasa picu gelombang kejut → lempar ke hazard + kebal ragdoll saat zirah utuh.
  - **Kolom Api Arena (Hazard):** Jebakan Gladiator | Dmg Sedang, Durasi 5 dtk | Sembur api berkala → paksa pindah posisi.

## 4. Technical Scope & Engine Recommendation

- **Platform Utama:** PC (Steam).
- **Rekomendasi Game Engine (Unity 3D):** PhysX stabil untuk simulasi *active ragdoll* & knockback, C# cepat untuk prototyping, dukungan VFX kartun non-gore & integrasi Steamworks SDK.

---

## Bagian B: PRD Teknis Baseline (Diberikan ke Agen AI — `gemini-code-1796039556121.md`)

- **Working Title:** Cluck of the Colosseum (Judul Final: **Cluckosseum**)
- **Tech Stack:** Unity 3D (`6000.6.8f1`, URP), C# (.NET Standard 2.1), Unity Input System, Constraint: NO gore / realistic blood (stylized feather burst particles + hit flash + knockback).
- **Core Gameplay Loop:** Main Menu → Arena Duel (Peck Attack Light, Jump Kick Heavy, Wing Block 70% damage reduction, Feather Dash i-frames, Stamina Regen) → Win Round → Earn Arena Gold → Upgrade Screen (+HP, +Damage, +Stamina Regen) → Next Challenger → Final Boss Champion Arena (Phase 2 HP < 50% + Shockwave Jump) → Victory / KO Screen.
- **Folder Structure (`Assets/_Project/`):** `Scripts/{Core,Combat,Player,AI,UI}`, `Prefabs/`, `ScriptableObjects/`, `Art/{Models,Textures,UI}`, `Audio/{BGM,SFX}`, `Scenes/{MainMenu.unity,ArenaBattle.unity}`.
- **8 Spesifikasi Skrip Inti:** `FighterStats.cs`, `CombatController.cs`, `PlayerController.cs`, `EnemyAIController.cs` + `EnemyConfigSO.cs`, `ArenaCameraController.cs`, `GameManager.cs`, `HUDController.cs`, `AudioManager.cs`.
- **Asset Swap Strategy:** Primitive prototype di bawah child `VisualRoot` pada setiap prefab karakter + arena silinder radius 15m + slot material/UI/audio null-safe.
- **4 Fase Eksekusi:** Phase 1 (Scaffold & Core) → Phase 2 (Enemy AI & Loop) → Phase 3 (UI & Audio) → Phase 4 (Polish & Verification).
