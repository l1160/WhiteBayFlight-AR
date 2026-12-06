# 白湾飞行 AR

这是一个 Android 图像跟踪飞行项目。识别图卡后，手机实景上会出现白湾机场和第三人称飞机。可以操纵飞机完成起飞、穿越三个航线圈和辅助返航。图卡离开画面时任务暂停，再次识别后恢复。

## 手机上使用

1. 下载并安装 [WhiteBayFlightAR.apk](https://github.com/l1160/WhiteBayFlight-AR/releases/download/v1.0.0/WhiteBayFlightAR.apk)。Android 应用包名为 **com.skyisland.whitebayar**。
2. 在 [EasyAR 开发中心](https://www.easyar.cn/) 创建支持图像跟踪的 EasyAR Sense 许可证，Android 包名填写 **com.skyisland.whitebayar**。
3. 打开应用，在授权界面粘贴许可证，点 **启用授权并开启相机**并允许相机权限。许可证通过 EasyAR SDK 校验，成功后保存在这台设备的应用设置中。
4. 将本目录的 **白湾飞行识别卡.png** 打印为 **180 毫米宽**并保持原比例。把卡平放，避免反光，手机镜头尽量完整对准卡面。

## 飞行

点 **起飞**进入滑跑。摇杆左右转向、上下爬升或下降，右下方滑条调节油门。顺序穿过三个航线圈，金色表示当前目标。然后点 **返航**进行辅助降落。结算后点 **重飞**回到跑道。

## Unity 工程

- 配套编辑器为 Unity 2022.3.50f1c1。需要 Android Build Support、Android SDK、NDK r23b 和 JDK 11。
- 首次打开源码前，从 [EasyAR 官方下载页](https://www.easyar.cn/view/download.html) 获取 EasyAR Sense Unity Plugin 4003.2.0，将原始包 `com.easyar.sense-4003.2.0+5332.a9f798278.tgz` 放入 `Packages/`。工程清单引用这个本地文件。正式场景是 Assets/Scenes/WhiteBayEasyAR.unity。
- **白湾飞行 AR → 打开沙盘预览**用来在电脑上验证模型和玩法。可以点触屏控件，也可以用空格触发操作，W/A/S/D 操纵，E/Q 调油门。
- **白湾飞行 AR → 生成 EasyAR 场景**重新装配官方图像追踪会话。**白湾飞行 AR → 打包 Android APK**导出应用。
- 项目采用 EasyAR 官方支持的 [手动初始化流程](https://www.easyar.cn/doc/zh-cn/develop/unity/fundamentals/initialization.html)。手机端验证授权成功后才启动相机会话。
