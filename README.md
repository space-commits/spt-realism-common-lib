# Realism Common Lib

The glue that holds Realism together.

Shared BepInEx client plugin that the other Realism client mods are built on. It holds the common infrastructure: events, game and player state, shared Harmony patches, stat modifier stacks, the input patch pipeline, shared keybinds, and the client side of Realism's item stats.

It has no gameplay of its own, it's purely a dependency for the Realism project and third party modders who want to create mods part of the same ecosystem. Install it with any mod that depends on it, together with `spt-realism-common-lib-prepatch`, which adds the item stat fields it reads.

## Building

**Requirements:** the [.NET 10 SDK](https://dotnet.microsoft.com/download) and an SPT 4.1.x install.

### Get the dependencies

Clone these repos into the same parent folder as this one, keeping their folder names:

- [spt-realism-common-lib-schema](https://github.com/space-commits/spt-realism-common-lib-schema)
- [spt-realism-common-lib-prepatch](https://github.com/space-commits/spt-realism-common-lib-prepatch)

```
<any folder>\
  SptPath.user.props
  spt-realism-common-lib\
  spt-realism-common-lib-schema\
  spt-realism-common-lib-prepatch\
```

### Set `SptDir`

`SptDir` is the SPT install folder. The build reads the game, BepInEx and SPT assemblies from it.

The easiest way is a `SptPath.user.props` file in the parent folder, next to the repos. It applies to every repo in that folder:

```xml
<Project>
  <PropertyGroup>
    <SptDir>C:\Games\SPT</SptDir>
  </PropertyGroup>
</Project>
```

Other ways, which take priority over the file:
- an `SptDir` environment variable;
- on the command line: `dotnet build -p:SptDir="C:\Games\SPT"`.

You can also put `SptPath.user.props` in this repo's folder (it's gitignored). If your SPT server isn't in `SptDir\SPT_Runtime`, also set `SptServerDir` to the folder with `SPT.Server.exe`.

### Copy builds into your SPT install (optional)

By default a build only writes to this repo's `bin` folder. To have it copied into your SPT install too, add `<DeployToSpt>true</DeployToSpt>` to `SptPath.user.props`, or pass `-p:DeployToSpt=true`. Close the game and the SPT server first, or the copy fails on locked files.

### Build

```powershell
dotnet build -c Release
```

The Realism client mods compile against a copy of `Assembly-CSharp.dll` with the members that `spt-realism-common-lib-prepatch` adds. The build generates it automatically (in `spt-realism-common-lib-prepatch\References`, never committed), the first time and whenever the prepatcher or the game changes.

With `DeployToSpt`, the build copies `spt-realism-common-lib.dll` into `BepInEx\plugins\Realism` in your SPT install.
