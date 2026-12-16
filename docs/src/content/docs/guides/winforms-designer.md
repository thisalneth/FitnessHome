---
title: Visual Studio WinForms Designer
description: Conventions that keep every Form, UserControl, modal dialog, and custom component openable in Visual Studio WinForms Designer.
---

Every Form, dashboard tab, custom control (`SidebarButton`, `MembershipCard`), and modal message dialog in `src/FitnessHome.Desktop` supports opening directly in Visual Studio WinForms Designer.

## Required constructor and lifecycle pattern

1. **Parameterless Designer constructor:** Every `Form` and `UserControl` exposes a true zero-argument constructor marked `[EditorBrowsable(EditorBrowsableState.Never)]` that calls only `InitializeComponent()`.
2. **Explicit DI constructor:** The runtime constructor carrying injected `Core` services is marked `[ActivatorUtilitiesConstructor]` so `Microsoft.Extensions.DependencyInjection` always picks it cleanly.
3. **Design-time guards:** Every `Load`, `Shown`, `Resize`, and `RefreshDataAsync` entry point exits immediately when `DesignModeHelper.IsDesignMode(this)` returns `true`. No database calls, timers, or Win32 `RoundedCorners` P/Invokes execute inside the Visual Studio Designer process.
4. **Runtime property hygiene:** Public runtime-only properties carry both `[Browsable(false)]` and `[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]` so the Designer never serializes transient DTOs or state into `*.Designer.cs`.

## Automated regression check

`AdminAndInquiryTests.WinFormsDesignerCompatibility_EveryFormAndUserControlHasParameterlessConstructor` scans `FitnessHome.Desktop.dll` via reflection on every `dotnet test` run and fails if any new `Form` or `UserControl` is added without a public parameterless constructor.
