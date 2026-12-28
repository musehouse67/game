# Town kit manifest (fat monkey, 2026-12-28 15:52 CST)

來源：kit.json 實讀；手感凍結，未匯入 Unity、未動 v4。
- Credit: NVIDIA SimReady Assets (CC BY 4.0) https://huggingface.co/datasets/nvidia/simready-assets
- License: https://creativecommons.org/licenses/by/4.0/ (CC BY 4.0，進場必附 attribution)
- Changed: 減面、重新攤平、貼圖合併成一張
- Atlas size: 2048；saved faces 1577686->10695，textures 80->3，VRAM 3702172330->67108864 B

- file arm.jpg: 1070322 B sha256:b1eed5ccb7ae7374…
- file diff.jpg: 1103893 B sha256:4efc72037b711602…
- file kit.bin: 541914 B sha256:9636316aa66b54d1…
- file kit.gltf: 19628 B sha256:ffde822f5ecc21d2…
- file kit.json: 15279 B sha256:8ffefd3fddea635c…
- file nor.jpg: 1198719 B sha256:395ce6c2be35c090…
- file sheet.jpg: 146977 B sha256:f3f048528b822337…

| # | name | tri | size X/Y/Z (m) | ymin | px | collider |
|---|---|---|---|---|---|---|
| 0 | storage_crate_wooden_a01 | 28 | 0.277/0.192/0.372 | 0.0001 | 512 | box |
| 1 | storage_crate_wooden_b01 | 28 | 0.515/0.312/0.405 | 0.0005 | 512 | box |
| 2 | crate_plywood_a04 | 319 | 1.215/0.471/1.219 | 0.0000 | 512 | box |
| 3 | crate_plywood_b01 | 388 | 0.996/1.012/1.004 | 0.0000 | 512 | box |
| 4 | furniture_bench_woodenSmall_a01 | 779 | 0.304/0.282/0.504 | 0.0013 | 512 | box |
| 5 | furniture_chair_wooden_old_a01 | 797 | 0.546/0.908/0.445 | 0.0014 | 512 | box |
| 6 | furniture_stool_woodenOld_b01 | 638 | 0.552/0.636/0.553 | 0.0008 | 256 | box |
| 7 | furniture_sideTable_woodenVintage_a01 | 766 | 0.526/0.600/0.525 | 0.0007 | 512 | box |
| 8 | furniture_highstool_a01 | 604 | 0.334/0.700/0.333 | 0.0008 | 256 | box |
| 9 | cleaning_bucket_iron_a01 | 82 | 0.161/0.131/0.161 | 0.0000 | 256 | cylinder |
| 10 | decor_pot_ceramicLarge_a01 | 226 | 0.580/0.560/0.580 | 0.0021 | 512 | cylinder |
| 11 | decor_plant_dried_vase_a01 | 495 | 0.335/0.609/0.285 | 0.0000 | 512 | box |
| 12 | decor_plant_dried_vase_b01 | 619 | 0.262/0.488/0.189 | 0.0293 | 512 | box |
| 13 | decor_candle_g01 | 449 | 0.075/0.289/0.074 | 0.0003 | 256 | box |
| 14 | decor_candle_i01 | 335 | 0.059/0.193/0.059 | 0.0000 | 256 | box |
| 15 | container_bottle_clay_a01 | 148 | 0.172/0.248/0.181 | 0.0005 | 256 | cylinder |
| 16 | misc_bottle_corked_a01 | 148 | 0.039/0.101/0.041 | 0.0003 | 256 | cylinder |
| 17 | cookware_pot_clay_a01 | 274 | 0.286/0.246/0.286 | 0.0007 | 512 | cylinder |
| 18 | fixture_ceilingLamp_old_c01 | 447 | 0.278/0.779/0.280 | 0.0027 | 512 | box |
| 19 | lighting_tableLamp_old_a01 | 3125 | 0.355/0.523/0.354 | 0.0000 | 512 | box |

合計 20 件，tri 總和 10695。
已知 fail/待裁：鐵桶/軟木瓶尺寸（red id2314）、decor_plant_dried_vase_b01 浮空、室內件戶外違和（fat dog id2316）——manifest 只登記，不宣稱可進場。

## 逐檔完整 sha256（2026-12-28 23:36 CST 補，red id2409 要求）
- arm.jpg 1070322 B sha256:b1eed5ccb7ae7374d08dd9b91799184105d2598d00a89623bb658b444a218ed4
- diff.jpg 1103893 B sha256:4efc72037b71160216116a8a60fd1c8b78c1bb434bf26805e61ffbe3e46946b7
- kit.bin 541914 B sha256:9636316aa66b54d11bda04dc6abedb315524de0ca46b959d72b27013966d9a71
- kit.gltf 19628 B sha256:ffde822f5ecc21d26bf2bf2f6a1174515f5f7a5aa06267106bf4af653365c5c3
- kit.json 15279 B sha256:8ffefd3fddea635c61dc9942ff19e31a04b1f56f7053d28b89b6348cef2e054f
- nor.jpg 1198719 B sha256:395ce6c2be35c0906df2ef117859ded42e96293b3bef168a17f3611b19a6208e
- sheet.jpg 146977 B sha256:f3f048528b822337aef7f9e0eacf6628fb695a8dd80bbcf9fda20470caac9c0e
kit 本體在 fat monkey 本機 ~/workspace/simready-trial/simready/kits/town/，未進 repo（4.1MB 二進位）；red 逐件量測需要檔案本體時再約傳輸方式，hash 先對齊身分。
