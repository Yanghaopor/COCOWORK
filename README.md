# COCOWORK

在项目目录输入 `coco`，就能在终端里经营一家公司。招聘 AI 员工、任命总经理、拆分开发任务、逐级审批交付，也可以读同事聊天和邮件，或切换到 RP 酒馆。

[English quick start](#english-quick-start) · [工位联动](#隔桌互动) · [派工与聊天](#让员工执行任务) · [更换模型](#选择模型) · [English UI](COCO-English.png)

<picture>
  <source media="(prefers-reduced-motion: reduce)" srcset="COCO-Boss.png">
  <img src="COCO-Desks.gif" alt="终端办公室里，员工隔桌传纸飞机、陪猫玩、让信鸽送邮件">
</picture>

[观看无对白动画短片《纸飞机》 / Paper Flight · 40s](COCO-40s.mp4) · 1080p60

配乐选自 congusbongus 的 [Raspberry Jam](https://nullrights.com/track/r7odobnusm)（CC0），为短片重新剪辑。

[工位互动与程序拟声 · 44 秒](COCO-Office.mp4) · [16 个原型全动作连播 · 84 秒](COCO-Live-16.mp4) · [同事聊天](COCO-Chat.png)

## English quick start

COCO runs inside an existing Windows terminal. Windows 10 or 11 with Windows PowerShell 5.1 is sufficient. Install Git to clone this repository. Install and sign in to your preferred CLI before sending work. Model requests can incur costs.

```powershell
git clone https://github.com/Yanghaopor/COCOWORK.git
cd COCOWORK
.\COCO.cmd --install
```

Keep the installation folder. Open a new terminal **in your project folder** and run `coco`. First launch creates a local project identity. Run `coco init` for setup only. Windows display language selects Chinese or English. To override it for a PowerShell session, set `$env:COCO_LANG='en'` or `$env:COCO_LANG='zh'` before launch.

1. Open **7 Setup** to enter shared requirements. Use **H** to hire and **G** to appoint a manager. Use **B** for a team proposal and **S** for a project plan. Review proposals on **4**.
2. Select an employee on **2 Team** and press **N** to assign work. You can also press **F6** in Chat or Mail to review a draft as a task. Research and verification are read-only. **Development can modify files before delivery is approved.** Press **F2** to finish editing a field, then **F2** on the form to submit.
3. Click tabs, employees and footer actions. Click **COCO** for navigation, **More** for extra actions or **L** to switch the selected person's model. **F5** refreshes the list and **M** accepts a manual ID. Save with **F2**. Press **?** for shortcuts.
4. Keep the terminal open. **3 Tasks** shows progress and **4 Review** shows approvals. Chat and mail are separate from project tools. **9 Tavern** uses an independent roleplay save. **8 Tools** checks CLI versions. Updates require a separate **Y** confirmation.
5. In the office, press **D** for a local project overview. **R** drafts an assessment and **T** drafts read-only checks. On **3 Tasks**, use **F** to filter, **O** to jump upstream and **T** on an approved development task to assign a verification. Check the person and scope before confirming with **F2**.
6. Try **F** for 78 moves, **I** for a care gesture, **K** for two desks. Press **Tab** to change partners, **End** for a paper plane, **Enter** to play locally. **C** or **M** in the duo picker drafts an editable conversation or internal mail. Press **F2** to start the model turns. Click a delivery or press **O** to read it. **V** then **T** plays the full reel.

## 安装与创建项目

在 Windows 的 PowerShell 或 CMD 中安装一次。

```powershell
git clone https://github.com/Yanghaopor/COCOWORK.git
cd COCOWORK
.\COCO.cmd --install
```

安装器把 `coco.cmd` 放进当前用户的 `%USERPROFILE%\.local\bin`，必要时把这个目录加入用户 PATH。保留源码目录，移动后在新位置重新安装。旧终端若找不到命令，重新打开终端即可。

进入要开发的空文件夹或现有项目，运行下面一行。

```powershell
coco
```

首次运行创建 `.coco/project.json` 并打开工作台，再次运行恢复当前目录的项目。按 **7** 填写全员项目要求，**H** 招聘，**S** 拆解项目，**N** 直接派工。初始化只建立项目身份和本机账册，不修改原有源码、初始化 Git 仓库或上传目录。实际生成代码需要给员工派发开发任务。

界面按 [Windows 显示语言](https://learn.microsoft.com/en-us/windows/win32/api/winnls/nf-winnls-getuserdefaultuilanguage) 自动选择，中文系统显示简体中文，其他系统默认英文。PowerShell 可用 `$env:COCO_LANG='en'` 或 `$env:COCO_LANG='zh'` 临时指定，CMD 可用 `set COCO_LANG=en`。关闭该终端后恢复默认。已有员工姓名、岗位、项目要求、对话和剧情原文会保留。

| 命令 | 用途 |
| --- | --- |
| `coco` | 创建或打开当前项目 |
| `coco init` | 仅初始化，保留已有配置，不进入工作台，不运行模型 |
| `coco --boss` | 回到默认公司 |
| `coco --rp` | 打开默认酒馆。项目内按 9 可打开项目自己的酒馆 |
| `coco --gallery` | 查看原型和动作 |
| `coco --check` | 仅检查工具版本 |
| `coco --help` | 查看命令帮助 |

新项目会复制默认公司的在职团队、汇报关系、岗位、模型和声音设置。私人记忆、对话、派工、项目要求和总经理终审授权不随团队复制。之后各项目独立保存。在另一个目录运行 `coco` 即可切换项目。

## 从源码运行

在现有的 Windows Terminal、CMD 或 PowerShell 里运行，工作台、内部聊天、邮件、审批、文件浏览、角色卡和酒馆都在同一个终端里。支持 Windows 10/11 自带的 Windows PowerShell 5.1 和 .NET Framework，无需另装 SDK。建议 121×36，最小 39×14。工作台会随窗口缩放，较窄时用 Tab 切换列表和详情。

| PowerShell 命令 | 打开的页面 |
| --- | --- |
| `.\COCO.cmd --gallery` | 原型图鉴。按 O 进入公司，L 进入酒馆 |
| `.\COCO.cmd --project` | 为终端当前目录创建或打开项目 |
| `.\Boss.cmd` 或 `.\COCO.cmd --boss` | 老板工作台。按 9 进酒馆 |
| `.\Boss.cmd --rp` 或 `.\COCO.cmd --rp` | 直接进入 RP 酒馆，首次打开有《雨灯酒馆》和两名角色 |
| `.\COCO.cmd --check` | 只查看 CLI 的本机版本、最新版本及更新条件 |

[办公室](COCO-Boss.png) · [同事聊天](COCO-Chat.png) · [转为任务](COCO-Task.png) · [只读验收](COCO-Work.png) · [模型列表](COCO-Models.png) · [酒馆](COCO-RP.png) · [酒馆有声回放](COCO-RP.mp4) · [拟声试听](COCO-Voice.wav) · [动作库](COCO-Moves.png)

截图和新版视频由程序的 ANSI 终端输出渲染，使用独立测试账册。工位视频里的邮件是演示台词，音效由 COCO 生成。聊天截图记录了两名 Codex Luna 员工的实际对话。模型截图使用示例 Harness 列表。酒馆视频保留此前界面，回放了两次 Luna 回复，略去模型等待时间。

## 工作台按键

- **1 办公室 · 2 员工 · 3 任务 · 4 审批 · 5 聊天 · 6 邮箱 · 7 设置 · 8 工具 · 9 酒馆**。按 `?` 或 F1 查看当前模式的帮助，Esc 返回，Q 退出。图鉴内打开的工作台退出后会回到图鉴。
- 点左上角 COCO 打开导航，点「更多」展开当前页的操作。标签、工位、会话、模型、表单字段、滚动条、编辑光标和底栏都支持鼠标。滚轮滚动指针所在栏。也可用方向键选择，Enter 打开，PgUp / PgDn 翻页，Home / End 到首尾。
- 表单上下选择字段，左右切换选项，Enter 编辑。支持中文输入、Ctrl+A、Ctrl+V 和 Ctrl+Y 复制。多行编辑按 Enter 换行，**F2 结束编辑，回到表单再按 F2 提交**。路径字段按 B 浏览，左方向键回上级，空格选当前目录，Enter 选角色卡。
- 聊天和酒馆按 Enter 开始输入，**F2 或 Ctrl+Enter 发送**。Esc 暂存为本次会话的草稿。输入期间字母和数字会写入正文。

## 开公司

1. 按 **7** 填写目标、开发规范、验收命令和禁改范围。`coco` 自动绑定启动目录。默认公司可手选目录，只处理人事或内部沟通时可留空。
2. 按 **2** 看组织，**H** 招聘，**E** 编辑。可设姓名、职位、部门、直属上级、性格、岗位职责、记忆、执行器、模型和音色。开启“AI 自拟档案”后，员工提交姓名、性格和职责方案，经审批生效。
3. 按 **G** 任命总经理，**B** 写下业务和编制构想，决定最多增聘几人。总经理提出组织方案，系统核对在职人员、人数、姓名和汇报关系。增聘人员默认用 Codex `gpt-6-luna`。更换执行器或模型从下一次调用生效。
4. 按 **S** 让负责人拆解项目，或 **N** 直接派开发、验证、调研任务。拆单经批准后按依赖顺序执行。每单保留派工时的目录和全员要求。员工还会收到岗位和任务提示词、个人性格与记忆、相关往来、上游交付及 [humanizer-zh](company/skills/humanizer-zh/SKILL.md) 中文写作技能（[MIT 许可](company/skills/humanizer-zh/LICENSE)）。
5. 按 **4** 看审批。直属上级先审，可退回修改、同意后上报或请更高层决定。自动退回最多两次。默认由老板终审。开启“授权终审”后，总经理可以批准下属交付、执行组织和分工方案。总经理本人的开发交付仍由老板决定。老板可按 A 批准、R 退回、X 否决。
6. **3** 打开任务中心。D 在终端内看目录和文本，Y 复制报告，R 重试失败或中断的任务，J 交接。P 暂停新派工，Z 停止当前轮，关闭工作台后调度停止。

**开发任务可直接改写所选项目，审批针对交付结果。停止或否决不会回滚已写入的文件。** 验证和调研使用只读权限。原有 Git 工作树交付记录保留，旧任务仍可查验和应用已批准的本地补丁。

在员工页按 **X** 后按 **Y** 确认解雇。相关执行会停止，下属改向原上级汇报，未完成的工作进入待交接状态。直属上级是老板时由老板重新指派。离职档案、工号、往来和审批记录保留，旧工号不复用。

### 让员工执行任务

**在 2 员工里选人，按 N 派工。** 如已在聊天或邮箱里写好内容，按 **F6 转为任务** 会带入收件员工和草稿。也可以点击自己已发的某条消息，再按 F6。没有草稿和选中消息时，使用最近一次发给该员工的正文。员工的话不会自动变成派工指令。

| 要做什么 | 任务类型 | 可直接填写的任务提示词 |
| --- | --- | --- |
| 查看项目或本地信息 | 调研，F6 默认选中 | 读取 README 和测试配置，列出启动命令与测试入口，附文件名。 |
| 核对结果 | 验证 | 运行现有只读检查，报告实际通过数、失败项和无法验证的部分。 |
| 实现功能 | 开发 | 修复空列表时的异常，补一条回归测试，运行测试并说明改动文件。 |

检查负责人、类型、标题和提示词。按 **F2** 加入队列，Esc 取消并回到原来的输入位置。编辑单个字段时先按 F2 结束编辑。可在 **3 任务** 看当前阶段和报告，**4 审批** 处理请示与交付，**6 邮箱** 查看员工发给老板的内部邮件。验证步骤若需写缓存或构建产物，可能需要另派开发任务。

办公室按 **D** 打开工作简报。左栏列出待批、受阻、执行中的工作和最近八项交付。右栏显示本地识别到的技术栈、入口、文档、测试和建议命令。**Tab** 换栏，**F5** 重新扫描，**Y** 复制简报。扫描有深度和数量上限，会跳过隐藏目录、联接点和网络共享。只检查文件名和有限大小的 package.json，不运行项目脚本。**R** 起草调研任务，**T** 起草只读验收。

- 在 **3 任务** 按 **F** 切换未结项、需要处理、工作单、往来、已交付等筛选。**O** 查阻塞来源或上游，**]** 看待启动的下一单。开发单获批后，独立验收单才能开始。上游失败、离职交接或取消时，下游会注明原因和工单号。重试仍需等上游完成。对于被否决或取消的前置任务，可由老板在紧接的下一单按 **J** 重新指派。
- 已批准的开发单按 **T** 发起验收，优先选择另一位有测试职责的员工。已有验收单在处理时，T 直接打开原单。核对人选与验收内容后按 **F2**。验收保留前置任务、交付报告与最近的执行记录。普通项目核对当前目录，旧版独立工作树任务仍关联原工作树，核对仓库、分支和交付快照，发现变化时停止验收。验收也需走审批。
- 员工在工作报告里请同事协作时，首封回信或首条回应会优先于该单的自动审批处理。报告显示关联的同事反馈。按 **C** 或 **M** 可打开最近的相关聊天或邮件。协作消息可征求建议，不能充当其他员工运行过测试的凭证。员工的会话私记仅在本人继续同一段对话时提供。

<details>
<summary>查看聊天转派工表单和一次实际验收</summary>

![把聊天草稿转为调研任务](COCO-Task.png)

在独立的咖啡角示例项目中，总经理组建了开发和测试团队并拆单。开发员工提交实现并征求测试建议。经理批准开发单后，测试员工独立运行 `node smoke.cjs`，通过 4 项断言。下图展示开发与验收的依赖关系，以及测试员工和审批人各自的命令退出码。三人均使用 Codex `gpt-6-luna`。

![测试员工的只读验收与经理审批记录](COCO-Work.png)

</details>

### 沟通与情绪

- **5 聊天、6 邮箱** 分开查看。N 联系员工，D 让两位员工互发，按 / 搜索，F 按员工筛选，I 只看未读。Enter 回复，Tab 或左右键切换对象，Y 复制当前会话。员工页按 C / M 打开该员工的聊天或邮件。所有邮件仅在 COCO 内部流转。
- 聊天、邮件和人事提案使用单独的工作目录。会话带有本机时间和时区偏移，问时间不需要授权。聊天中的口头同意不会开启命令执行。宽屏会在右栏显示收件员工、当前模型和在办任务。
- 工作队列一次处理一轮，老板发给员工的直接消息或邮件另有一个回复名额。多条直接消息按顺序处理，避免回复串线。保持工作台打开。会话中按 **!** 看运行详情，失败或中断后按 **R** 重试，暂停派工后按 **P** 恢复。异常退出时仍在执行、尚未答复的直接消息，下次启动最多自动恢复一次。手动停止的轮次和中断的开发任务需手动重试。
- 同事聊天最多三轮，邮件一发一回。默认有两名以上在职员工时可在空闲期主动聊天，每半小时最多一组，每天最多四组。按 7 可关闭。**主动聊天、派工、审批和酒馆接话都会实际调用模型并消耗额度。**
- 草稿按会话和收件人分别保留在本次运行中。滚动查看旧消息时，新消息不会把阅读位置拉回底部。按 **End** 回到最新消息。系统批复、离职通知与员工回复不会自动填进任务正文。
- 工位随执行、沟通、等待、审批和情绪变化。按 **Tab** 查看公司动态，**V** 看动作演示，**W** 看静态工位照。

### 隔桌互动

在 **1 办公室** 用方向键选人，或从 **2 员工** 打开档案。

| 想做什么 | 操作 |
| --- | --- |
| 扔纸团 | **K** 选联动，**Tab** 换搭档，**Enter** 开始。两位在职员工就能玩，搭档不在同一页也可以 |
| 传纸飞机 | **K → End → Enter**。联动还包括飞鸽传书、表情接龙、滑板咖啡和接力比心 |
| 让这两位真聊几句 | 在联动选择页按 **C** 或 **M**，带入人选和与动作相关的可编辑话题。核对后按 **F2** 发起，Esc 取消 |
| 看谁给谁发了什么 | 同事内部邮件用信鸽送达，聊天用气泡传递。点击空中的信件、气泡或底部提示，或按 **O** 进入对应会话。错过时按 Tab 看公司动态 |
| 给员工打气 | **I** 选摸头、送花等动作，按 **Enter** 互动。会舒缓压力，员工档案保留最近的关怀，员工本人一天内与老板聊天时可自然提起 |
| 看动作、换人、收藏 | **F** 打开动作库，数字 **1–8** 或左右键切换分类。上下键、滚轮或鼠标选择，Tab 换人，**S** 收藏或取消收藏，第 8 栏查看收藏。点击时间线定位，句号逐帧查看 |

**看动画、播放联动和关怀动作都在本机完成，不会创建工单、发出消息或调用模型。** 开启主动聊天后，空闲工位还会偶尔互传小物件。自动聊天有独立的频率限制，按 **7** 可关闭。老板可单独打开聊天和邮箱，邮件不会发往外部地址。

![动作库中的猫踩键盘](COCO-Moves.png)

## RP 酒馆

第一次可直接在《雨灯酒馆》回复乔麦，或按 Tab 让闻舟接话。进入酒馆时公司派工和主动聊天挂起，Esc 回公司后恢复原先的派工状态。有员工正在执行时，需等本轮完成或按 Z 确认停止。

| 按键 | 用途 |
| --- | --- |
| Enter、F2 | 输入、发送。可以用 `*动作*` 描述场景，用 `@角色名` 点名 |
| Tab / 上下键、K、Z | 选下一位说话者、直接接话、停止本轮 |
| G、J | 配置或查看玩家人设、世界、导演提示词、共享剧情备忘、每轮接话人数 |
| A、E、X | 新建或参考员工创建角色、编辑角色、安排上场或退场。参考员工不会复制公司个人记忆 |
| L | 切换当前角色的执行器和模型，只影响当前故事里的这个角色 |
| I、O | 导入 JSON / PNG 角色卡、导出当前角色的 V2 JSON 卡，导出不含私记和聊天 |
| N、F、B | 新故事、切换存档、另存完整剧情分支 |
| R、左右键 | 给最后一条角色发言生成另一版，切换保留的候选。之后只使用选中版本及其记忆 |
| Y、PgUp / PgDn | 复制当前故事的对话、翻阅历史 |

内置的 RP Harness 按角色组装场景、人设、角色卡、私记、世界书、近期对话和导演提示词。每轮 1–4 位出场角色依次发言，每人调用一次所选模型，后发言的人能看到前面的台词。上下文保留最近 48 条、约 22000 字的对话和当前角色最近 20 条记忆。长期线索可写进剧情备忘。按 N 创建的故事从空白角色表开始。

支持常见 Character Card V1 / V2 / V3 文本字段、`{{user}}` 和 `{{char}}`，以及常驻或被最近 6 条对话关键词触发的世界书条目。JSON 上限 2 MiB，PNG 上限 32 MiB，识别 `chara`、`ccv3` 的 tEXt 和未压缩 iTXt 元数据。导入前可核对内容。PNG 图片、扩展脚本、系统提示词和远程资源不加载。导出的文件在 `%LOCALAPPDATA%\COCO\tavern\cards`。

酒馆从独立的 `tavern\stage` 目录调用模型，只接收台词、心情和剧情记忆。公司文件、任务、审批和员工私记不会加入剧情提示词。Codex 酒馆调用使用临时只读会话并关闭命令和插件工具。其他执行器的权限限制依赖各自实现。

## 说话声

声音采用程序化拟声（Voice Blips）。中文按词组、拼音声母、韵母和声调生成短音节，英文用字母，数字用对应读音。停顿和句尾随标点变化，情绪影响音高、速度和力度。整个过程本地合成，使用 24 kHz 单声道音频，无需语音服务。

- 默认新聊天和角色台词发声，音量 40%。**0 静音或恢复，- / + 调音量**。在 7 设置中可关闭，或加入内部邮件。音量仅影响 COCO。启动和翻看旧记录不会自动播放。
- 员工及角色可选暖木、汽水、像素、星铃、电台、绵云，或按编号分配、单独静音。编辑档案时按 T 试听。聊天和酒馆里按空格重听或停止，`[` / `]` 切换前后发言。自动发声每条最长 9 秒，邮件 5 秒，手动重听最多 35 秒。标在星号里的角色动作不发声。
- [读音表](company/voice/readings.tsv.gz) 由 [pinyin-data 0.16.2](https://github.com/mozillazg/pinyin-data/tree/5294a278fbb187bd8fe966b7e83151e0416f22b3) 和 [phrase-pinyin-data 0.20.1](https://github.com/mozillazg/phrase-pinyin-data/tree/99b9fa87503f6598c94dd7c083c170b71675410b) 压缩整理，保留 44,440 个单字和 8,798 条有读音差异的词组。参见[单字许可](company/voice/LICENSE-pinyin-data)和[词组许可](company/voice/LICENSE-phrase-pinyin-data)。多音字和罕见人名可能读错。

## 数据和执行器

默认公司在 `%LOCALAPPDATA%\COCO`。每个项目的本地资料位于 `%LOCALAPPDATA%\COCO\projects\<目录标识>`，标识由项目 ID 和绝对目录共同确定。项目中的 `.coco/project.json` 只含格式版本、项目 ID 和显示名称。复制或移动整个目录后，新路径会启用独立的本地账册，原路径的队列留在原账册。备份时请同时保留项目配置和本地资料。

每份本地资料里的 `company.json` 保存公司账册，`tavern.json` 保存酒馆剧情，`.bak` 为上次保存副本。员工在 `employees`，离职标记为 `departed.txt`。同一账册只允许一个工作台写入。内容为明文，按私有资料保管，避免将密钥写入提示词或角色卡。

默认执行器为 [Codex CLI](https://developers.openai.com/codex/noninteractive/)，可以选择 Claude Code、Gemini CLI 或自定义 Harness 并填写模型 ID。原型形象独立于执行器。真实运行需要相应 CLI 已安装、已登录且有额度。

### 选择模型

在办公室、员工页、会话或酒馆里选中人，按 **L** 或点模型名。也可在招聘或编辑页面点「模型 ID」。选定模型后按 **F2 保存**，下一轮生效。换执行器时，先按一次 Esc 从列表回到表单，切换「执行器」，再打开模型列表。**F5** 刷新，**M** 手动输入。列表来源写在下方。

| 执行器 | 列表来源 |
| --- | --- |
| Codex | 调用本机 [App Server](https://developers.openai.com/codex/app-server/) 的 `model/list`，不可用时尝试本机模型缓存并标明来源。 |
| Claude Code | 解析 [Claude Code 设置](https://code.claude.com/docs/en/settings) 中的模型选项、允许列表和别名。 |
| Gemini CLI | 解析 [Gemini CLI 设置](https://geminicli.com/docs/reference/configuration/) 中的当前模型、自定义别名和常用别名。 |
| 自定义 Harness | 从 `COCO_HARNESS_MODELS` 指定的 JSON 文件读取。如果没有指定文件，调用 `COCO_HARNESS_EXE --list-models`，超时 10 秒。 |

Claude 和 Gemini 采用本机配置，列表不代表账号可用额度。自定义适配器输出 UTF-8 JSON，可返回字符串数组、`{"models":[{"id":"studio/code"}]}` 或 `{"data":[{"id":"studio/code"}]}`。隐藏项、禁用项、无效 ID 和重复项会被排除。若适配器只支持手填 ID，按 M 即可。

Codex 的默认连接使用临时会话，聊天和人事提案禁用本地命令，调研、验证、审批只读，开发可写入工作区。两条通道都会从 Codex 返回的事件中记录命令次数、退出状态和可识别的项目相对路径。执行记录不保存命令原文、输出或文件补丁。只通过命令行修改且没有产生文件变更事件的路径可能不会列出。自定义提供商、指定了其他服务地址或握手不兼容时会改用 `codex exec`。已送出的请求不会再通过另一条通道自动重发。若本机需要固定使用 CLI，可在启动前设 `$env:COCO_CODEX_TRANSPORT='cli'`。酒馆保持独立的只读调用。

自定义执行器需将 `COCO_HARNESS_EXE` 指向可信的本地 exe。通过 `--model` 和 `--sandbox read-only|workspace-write` 传参，以 UTF-8 标准输入传递提示词。适配器负责实施权限限制。成功退出码为 0，标准输出按提示词返回 JSON。公司任务包含 `text`、`decision`、`memory`、`mood`。组织方案增加 `members`，拆单增加 `tasks`，审批决定为 `approve`、`revise` 或 `up`。酒馆只读取 `text`、`mood`、`memory`。开发轮次限时 30 分钟，其他轮次 6 分钟。

## CLI 版本

启动时只检查。图鉴有差异时会列出本机和最新版本，工作台按 **8** 查看。按 U 核对批量更新清单，**按 Y 确认后才会安装**。未安装、来源不明、开发分支、预发布版本和检查失败的工具跳过。更新前请关闭相应工具。

检查范围限于花名册里的 16 种 CLI。支持核对全局 npm 包与命令入口、uv 管理的 Aider、标准位置的 Goose、Kimi Code 和 Antigravity。独立二进制按发布清单校验并在原位置留版本备份。Cursor 和 Hermes 仅核对发布信息，不自动切换渠道。每项更新后复查版本，失败不影响其余项目。

## 工位图鉴和动作

运行 `Office.cmd` 看 16 张静态工位照。也可以在 `COCO.cmd` 的图鉴、角色档案或花名册按 W，分别查看全员、单人或已招聘员工。角色和图鉴共用 `staff.txt` 中的点阵，桌椅可以左右翻转，人物保持原方向。静态工位保留角色原色与灰阶布景。动态模式为动物、工具和同事之间传递的物件单独上色。左右键翻页，Enter 放大，Q 返回。

在总览、档案、花名册按 V 或运行 `Office.cmd --live` 查看动作。16 个原型都能演出全部 **78 种动作**。每段编排 **72 帧**，目标为每秒 18 帧、每轮 4 秒。终端输出繁忙时按时钟前进，可能跳帧。W 保留静态图鉴。建议 Windows Terminal 的 CMD 窗口宽 121 列、高 36 行，每页最多四个工位。[观看新版动作预览](COCO-Live-16.mp4)。

### 动作演示按键

| 操作 | 按键 |
|---|---|
| 选择工位 | 1–4 或 Tab |
| 依次看完全部动作 | T 开始连播，再按 T 锁定当前动作 |
| 动作库与收藏 | F 打开，S 收藏，Enter 锁定动作，Esc 返回 |
| 翻页 | 左右方向键或 P / N |
| 切换并循环选中员工的动作 | 上下方向键或 K / J |
| 单人放大或返回多人工位 | Enter 或 Z |
| 暂停或继续 | 空格 |
| 暂停并向前走一帧 | .（英文句号） |
| 从头重播并锁定所选动作 | R |
| 自动巡场 | A |
| 切换全员和在职名册 | M |
| 返回原页面或退出演示 | Q 或 Esc |

工作 10 种，日常 8 种，关怀 6 种，创作 16 种，动物 16 种，休闲 16 种，双人联动 6 种。可以看同事折纸、敲鼓、让猫踩键盘，也能让两边工位接住和回传道具。四工位连播共 21 屏，约 84 秒。小窗口会重新分页。普通自动巡场每 12 秒翻页，手动选座后按 A 恢复。

图鉴按打开时的花名册排座，空位显示休息区或咖啡角。没有在职员工时可用全部原型演示。演示不代表真实工具进度。工作台及从工作台打开的演示共用公司收藏，独立图鉴的收藏仅限本次运行。

`Office.cmd` 通过 Windows PowerShell 的 Add-Type 在内存中加载 `office` 和 `company` 下的 C# 代码。无需另装 SDK。点击工位可以放大或还原，点击姓名选座，滚轮翻页。运行时不读取预览图或视频。`COCO-Desks.png` 是全员合照，`Office.png` 是静态图鉴首页，`Office-Live.png` 是动作演示的四人画面，`COCO-Office.mp4` 展示办公室互动和程序拟声。

## 看人和招聘

| 按键 | 用途 |
| --- | --- |
| 1–9、A–G | 打开相应角色的档案。红色名称代表在 PATH 中发现命令 |
| P / N | 切换上一个、下一个角色或翻页 |
| S | 在档案里为下一位员工挑选性格 |
| W | 原型工位照 |
| V | 动作演示 |
| O / L | 老板工作台 / RP 酒馆 |
| U | 版本检查与更新确认 |
| H | 在档案里招聘一位员工，直接写入本机花名册 |
| T | 查看花名册、CPU 使用率、可用内存和人数上限，再按一次返回 |
| R | 重新检查命令、系统余量和员工记录 |
| 0 / Q | 回到全员图鉴 / 退出 |

80×26 可以同屏查看全部 16 位角色。图鉴随窗口实时重排，较小的终端会分页，最小尺寸为 39×14。程序在运行时临时使用 UTF-8，按 Q 正常退出时恢复原代码页。

同一种工具可重复招聘。每位员工的工号独立，角色和性格保存在 `%LOCALAPPDATA%\COCO\employees\<工号>\profile.txt`。新招聘不会覆盖旧档案。只看图鉴不会创建员工。

## 名额估算

启动、图鉴按 R 或招聘时重新采样。按云端模型配合本机命令行工具的场景估算，规则集中在 [Company.Capacity](company/Process.cs)。

- 按逻辑处理器数量和 CPU 占用率估算空闲线程，预留 2 个，每位员工按 2 个计算。
- 取系统当前可用物理内存，预留 2048 MiB，每位员工按 1536 MiB 计算。
- 分别向下取整，取两者较小值，最低为 0。已聘人数达到上限或读取失败时暂停招聘，原有档案保留。

这是 Demo 的招聘预算。没有并发压测，未纳入本地模型显存消耗、实际工程编译负载、账户额度或服务端并发限制。

## 角色素材

角色和颜色在 `staff.txt` 中。每位角色包含一行资料、一行 RGB 调色板和 10 行宽 16 格的点阵，点号表示透明。保留角色编号和顺序以兼容已有档案。`Clawd.cmd` 保留了可单独运行的 Claude 小螃蟹。

## 启动和检查

在本目录的 CMD 窗口运行下列命令。带 `--print` 时按固定版面输出一次并退出，不招聘员工。

```cmd
COCO.cmd
Boss.cmd
Boss.cmd --rp
COCO.cmd --check
COCO.cmd --print
COCO.cmd --print 4
echo %ERRORLEVEL%
Office.cmd
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File tests\Check.ps1
```

检查总览是否显示 16 位人物，4 号应为黑白虎鲸。正常退出码为 0。离线回归使用临时命令目录和账册，覆盖 CMD 与 PowerShell 启动、中英文布局、鼠标操作、模型选择、项目隔离、人事、审批、交接、上游受阻、协作回信、执行记录、聊天转任务、消息恢复、逐帧动作差异、连播、跨页互动、程序拟声、角色卡、酒馆分支与记忆隔离。测试用本地适配器模拟模型列表，不调用模型或更新 CLI。

## 造型及接入参考

[Claude Code 终端造型](https://github.com/anthropics/claude-code/issues/24926) · [Codex 官方宠物](https://github.com/openai/codex/blob/main/codex-rs/tui/src/pets/catalog.rs) · [OpenCode 标志](https://opencode.ai/brand) · [DeepSeek Harness](https://github.com/deepseek-ai/deepseek-harness/blob/master/apps/cli/README.md) · [Copilot](https://brand.github.com/brand-identity/copilot) · [Pi](https://github.com/earendil-works/pi/blob/main/packages/coding-agent/examples/extensions/custom-header.ts)

[ACP 项目名录](https://github.com/agentclientprotocol/registry) · [Cline CLI](https://cline.bot/blog/introducing-cline-cli-2-0) · [Goose](https://goose-docs.ai/docs/guides/running-tasks/) · [Antigravity](https://antigravity.google/docs/cli/headless/) · [OpenClaw](https://docs.openclaw.ai/cli/agent) · [Hermes](https://github.com/NousResearch/hermes-agent/blob/main/website/docs/developer-guide/programmatic-integration.md) · [Aider](https://aider.chat/docs/scripting.html)
