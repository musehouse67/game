# 菌毯小鎮 v4 feel overhaul (2026-12-28)
pingu freehand-v3 裁決回應：拿掉手臂隔空刮、刀朝向穩定（低通+150deg/s上限+死區）、
刮速大增（寬30/42/56cm、pass0.55/0.75/1.0、dwell1.2/2.0/3.2）、深淺四態可讀、
升級差異放大、鋸咬容錯（吸附30cm/角度不失敗/8cm/4程/按住保底/高亮）、
菌毯節點 anti-sink 全面 audit（修前~27/54 patch+3/3節點沉入，修後0/54+0/3）、
植被密度增加（3400草叢合併mesh）。羽化預宣告見 evidence-v4/predeclaration-v4.txt
（f=2.0/2.8/3.8cm，有效半徑17.0/23.8/31.8cm，剖面線性單調，帶中點d=0.125）。
zip mycelium-v4-windows.zip 94514723 bytes
sha256 78bfff1a8b349c116557ed7f25f41a69b76974a43885c933e35394a88f7a8051
Linux selftest: audit sunk 0/54+0/3、jitter mean18.9deg/s max146.3(cap150)、
cancel depthDelta=0、saw grid 16/16、升級一輪內鋒正式、R/二次R hash一致。
證據本機 evidence-v4/（24截圖+contact sheet，已親看）。
未驗證：Windows實機開啟/RTX4060 FPS/聲音同步（雲端無GPU）。
