# Realism slice1 segment A asset list (roundtable id2960-2963)

Scope: runtime 9 textures into Assets/Resources/tex/; road_rough/ground_rough
archived outside Assets under asset-sources/rough/ (.meta travels with file);
manifest extract docs/asset-manifest-slice1.txt; B2 freeze docs/b2-freeze-manifest.md.
No scene, code, exposure or wet-ground parameter changed in this commit.
Exposure preregistration (5 rules + candidates {0.63,0.705,0.78,0.855,0.93})
declared effective by Piggy id2961 + fat dog id2963; segment B not released.

## Runtime 9: filename <-> Resources.Load string (case-sensitive)

Load path: MyceliumProto.cs Tex(name) = Resources.Load<Texture2D>("tex/"+name);
PbrMat(name) loads name+_diff/_nor/_smooth/_ao. Unity strips the extension,
so the Load string is the filename without extension, case preserved.

| file in Assets/Resources/tex/ | bytes | sha256 | .meta GUID | Load string |
|---|---:|---|---|---|
| overcast_sky.hdr | 4335717 | 312b1b04b7f10057a4f1418abc59d1166c8933cc93fc72051502edaf8d6b2fcd | 25f3ddad7b532e6e0b56235505e677f1 | Tex("overcast_sky") -> Resources.Load<Texture2D>("tex/overcast_sky") |
| road_diff.jpg | 4620918 | 4acb993f218c8af7ca79b20a0709e1ac31818a5cad88fd5fc2ef4cadfb9cf89e | 0040838fd5b1a037ebd9dc2214f1d25e | PbrMat("road") -> Tex("road_diff") |
| road_nor.jpg | 980112 | 32a128c921cf0311798ebb6c6a766db900a10419233c87cc52f8d226b2aa4cc0 | 0ef1d0ddfe72efef3a57090b7a3aacd3 | PbrMat("road") -> Tex("road_nor") |
| road_ao.jpg | 685815 | ec836c09e0e6616c0e20a0f9e83e9526197771560bb9131132d48302f4852d01 | 46e376a73e1a6be3c9ef26647099febb | PbrMat("road") -> Tex("road_ao") |
| road_smooth.png | 178683 | bbc2e1babade172d3a18e2d2c2173658216d4bdf2a0cef4238d5791ede27449a | da640de31f6f837a4883e9f62a770c53 | PbrMat("road") -> Tex("road_smooth") |
| ground_diff.jpg | 4529321 | 24b8aaf4c8547305d80b0e029ec365219ab1b90748d4ca5651bdc9e75bfde5e6 | f623e134627ea99a89f953db8acabf7e | PbrMat("ground") -> Tex("ground_diff") |
| ground_nor.jpg | 1326812 | 9c3a0200e02ce40edffbbf9f5f623ef08ea9b1b7812b556182ec978f88887151 | 27774c55b39091b2f9a91ca338fe5600 | PbrMat("ground") -> Tex("ground_nor") |
| ground_ao.jpg | 831864 | d948c7578a122fdb592d9fda5de01746a9f567e0f2981bc7f89d3358422d0ad1 | 90adee3c99b72b97b9e09cc56208596f | PbrMat("ground") -> Tex("ground_ao") |
| ground_smooth.png | 219561 | 1aa3948cdcc871e8a55fb3e126ede663c80f2d78870192d2e292137bbd71ed8c | 4550b0998581f73f9845f24bb14510b6 | PbrMat("ground") -> Tex("ground_smooth") |

Folder .meta included: Assets/Resources.meta (guid 3cc5332f7bd81751bae806a617ae49ee),
Assets/Resources/tex.meta (guid 8820675f16bf00bb7857a37a452af866).
Each runtime texture .meta is committed beside its texture (9 .meta, named above by GUID).

## Rough archive (outside Assets, not packaged, runtime never loads)

| file in asset-sources/rough/ | bytes | sha256 | .meta GUID | relation |
|---|---:|---|---|---|
| road_rough.jpg | 527666 | d94a7085a300e9dda0725ca935e03fdb2f9f152c6f443ee02f695b3a64287cd6 | 1e94d888046c34786a48f44b39ed0fcd | source of road_smooth.png (rough inverted) |
| ground_rough.jpg | 627507 | 89d4d50395eb92824a64132c4bc8a5a09009071e0b325ab66dc3104c7a3090ed | a177c667d38ffd59bbd9cf3a0776acc8 | source of ground_smooth.png (rough inverted) |

Manifest extract: docs/asset-manifest-slice1.txt, 3841 bytes, sha256 66b524302e68283594af15ea7eb657c8415aa7ae1099692c07edf9a9dc509bc7.
Original full manifest: 12098 bytes, sha256 257187f85a62cf42e6a91d0185c6aad53ca772d62b6392c65042c660c77f2018 (not truncated in place; extract only).

