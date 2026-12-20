# model

`osq model export` writes the game's models (HOB files with their HMT files) as glTF 2.0 or Wavefront OBJ, so
modders and developers can open them in a common 3D program.

Project: `src/OpenSquadron.Cli/` (command), `src/OpenSquadron.Core/Formats/Hob/` and `Formats/Hmt/` (readers),
`src/OpenSquadron.Core/Export/` (scene and writers), `src/OpenSquadron.Core/Imaging/` (PNG writer).

## Usage

```powershell
osq model export <source> <out-folder> [--format gltf|obj] [--lod 0..3] [--model <name>]
```

`<source>` is one of:

- the game folder, or a folder with `DATA.HDR` and `DATA.DAT`: every model in the archive;
- a folder unpacked by [`osq dat unpack`](dat.md): every `<name>_HOB` file under it;
- one `<name>_HOB` or `<name>_HMT` file: that model; the other file of the pair must be beside it.

`<out-folder>` must be empty or missing.

| Option | Meaning | Default |
|--------|---------|---------|
| `--format` | `gltf`: a `.gltf` file, a `.bin` buffer and PNG images. `obj`: an `.obj` and an `.mtl` file and PNG images. | `gltf` |
| `--lod` | Level of detail, 0 (the most detailed) to 3. Objects without a table for that level are skipped. | 0 |
| `--model` | Export only the model with this name (`ship`) or path (`data/crafts/ship`), case ignored; the names here are made up. | all |

Every object of a HOB file becomes its own file, in a folder per model that follows the path in the archive:

```text
<out-folder>/<package>/<folders>/<model>/<object>.gltf
                                         <object>.bin
                                         textures/<texture>.png
```

For one file as the source, the folder is `<out-folder>/<model>/`. The command prints one line per model (objects
and textures written, objects skipped) and a total. A HOB file without its HMT file is skipped with a message, as
is a model whose HMT file has no materials: the game does not load its HOB file. The exit code is 0 on success, 1
on an error (message on standard error) and 2 for wrong arguments (the errors and the usage on standard error).
`--help` (or `-h`) after the command prints its usage.

Export one model (a made-up name) as glTF, then every model at the first lower level of detail as OBJ:

```powershell
osq model export C:\Game C:\Work\models --model ship
osq model export C:\Game C:\Work\models-lod1 --format obj --lod 1
```

## Inputs and outputs

| Reads | Writes |
|-------|--------|
| [HOB](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md), [HMT](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hmt.md), [DAT/HDR](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/dat-hdr.md) | [glTF 2.0](https://registry.khronos.org/glTF/specs/2.0/glTF-2.0.html), OBJ with MTL, PNG (8-bit RGBA) |

### Validation

The readers check a file with the rules of the engine's model loader (`object_CheckHmt`, `object_CheckHob`) before
they read it, and stop with the loader's reason and the file path: a file too short, an offset, count or index out
of range, a loop in a chain, records that overlap, a scene tree nested too deep. One rule is the reader's own: a
part whose scene node belongs to another object of the file is rejected. Every model of the game reads without a
rejection.

### Mapping

| Game | glTF | OBJ |
|------|------|-----|
| Model space: right-handed, +Y down, front +Z | A root node named after the object turns it by 180° about Z: +Y up, front +Z. | The rotation and all node transforms are applied to the vertices. |
| Scene node (part) with pivot, scale, quaternion and offset | A node with translation, rotation and scale; named after the part, or `node<i>`. | One object (`o`) per part with triangles. |
| Triangle, quad | Triangles in the stored order; a quad is (0, 1, 2) and (0, 2, 3). The game draws the corners counter-clockwise seen from the front, as glTF does. | The same. |
| Hidden face | Left out. | Left out. |
| Normals of lit faces | `NORMAL`, negated and normalized: the stored normals point to the back of the face. | `vn` |
| Unlit face | The normal of its plane; the material uses `KHR_materials_unlit`. | `illum 0` |
| Colors | `COLOR_0` (RGBA), which tints the white base color. | `v x y z r g b`, without alpha. |
| UV, V growing downwards | `TEXCOORD_0` as stored. | `vt u 1-v` |
| Material and face flags | One material per HMT material and combination of unlit, translucent and two-sided; the name gets `_unlit`, `_blend` and `_2s`. Translucent faces blend (`BLEND`); a texture with transparent pixels masks (`MASK`). Two-sided faces are `doubleSided`. | `newmtl` with `map_Kd`; alpha modes and sides are lost. |
| Texture | Level 0 as PNG, decoded from all six pixel classes with color key and alpha map; wrap flags give `REPEAT` or `CLAMP_TO_EDGE`. | The same images. |
| Anchor | An empty child node `anchor:<name>` (`anchor:<name>:<i>` for several items) at the item's position. | Left out. |
| Collision shape | Left out. | Left out. |

## Engine code or C#

| Component | Implementation | Reason |
|-----------|----------------|--------|
| HOB and HMT readers | C# (`OpenSquadron.Core.Formats.Hob.HobFile`, `Formats.Hmt.HmtFile`) | The engine rewrites offsets to pointers in place and passes the data to the renderer; the tools need an object model. `scoundrel_api` exports no model reader. |
| Checks | C# (`HobCheck`, `HmtCheck`) | A port of `object_CheckHob` and `object_CheckHmt` with the same rules and reasons. |
| Pixel decoding | C# (`HmtTexture.DecodeRgba`) | Follows the renderer's converters; the engine converts to the device's formats. |
| Scene, glTF, OBJ, PNG writers | C# (`ModelSceneBuilder`, `GltfWriter`, `ObjWriter`, `PngWriter`) | The game never writes these formats. No library is used. |

The tests check every rule of the loader on synthetic files, valid and damaged, and the export on synthetic
models; as data-level tests, every model of the player's `DATA.DAT` reads, and exports at every level of detail it
has to glTF that passes a structural check of the specification's rules and to OBJ.

## Limitations

- No check through the engine's own reader yet: `scoundrel_api` does not export the loader's checks, so the C#
  port is not compared with them on the same files.
- Only the first (full-size) level of each texture is written.
- The HMT lighting values (ambient, diffuse, specular, shininess) are not exported: the materials are white, the
  vertex colors give the color.
- Anchor items keep their position only; their axes are not exported.
- No GLB, no import back into HOB or HMT.

## See also

- [HOB format](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hob.md)
- [HMT format](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/hmt.md)
- [object](https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/roguepc/object.md): how the game
  loads models
- [dat](dat.md): the archive that holds the models
- [Glossary](https://github.com/tst-re/OpenSquadron/blob/main/docs/glossary.md)
