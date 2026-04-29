# trend-insight 设计文档

## 产品概述

**名称**：trend-insight
**定位**：Claude Code Skill — AI 趋势分析工具
**核心价值**：在 Claude Code 中通过自然语言查询，获取专业级市场趋势分析报告，数据来源于真实爬取的中文+英文互联网热门平台。
**目标用户**：独立开发者、副业党、程序员/产品经理，用于做市场调研和决策支持。
**商业模式**：免费 + 捐赠，发布到 Claude Code Skill 市场。

---

## 命令接口

### 核心命令

```
/trend                           # 打开对话模式，AI 主动推荐热点方向
/trend 今天什么最火               # 自然语言查询
/trend 帮我看看 AI 创业的机会     # 自然语言查询
/trend 电商出海 --full            # 带参数查询
/trend refresh                   # 手动刷新数据缓存
```

### 设计原则
- 自然语言优先，不存在显式子命令（如 `/trend hot`）
- Skill 内置意图识别，判断用户是"查询"还是"发现"
- 第一次用 `/trend` 不带参数时，AI 主动分析用户背景，推荐合适方向

---

## 功能模块

### 1. 趋势查询
- 输入关键词，返回专业分析报告
- 支持 `--full` 参数获取完整报告（含数据详情）
- 输出结构：热度评分、关键趋势、机会切入、风险提示、数据来源

### 2. 热点发现
- `/trend hot` 或自然语言 "今天什么最火"
- 输出各行业热榜 + AI 个性化推荐
- 根据用户背景（供应链背景）做定制化推荐

### 3. 对比分析
- `/trend <关键词> vs <竞品>`
- 两个方向的横向对比

---

## 数据源

### 中文数据源（本土化）
| 平台 | 类型 | 优先级 |
|------|------|--------|
| 知乎 | JS 渲染 | P1 |
| 36kr | 静态 | P1 |
| 稀土掘金 | 静态+JS | P1 |
| 小红书 | JS 渲染 | P2（反爬严重） |

### 英文数据源（全球化）
| 平台 | 类型 | 优先级 |
|------|------|--------|
| TechCrunch | 静态 | P1 |
| Product Hunt | 官方 API | P1 |
| Hacker News | Firebase API | P1 |
| Twitter/X | API | P2（需开发者账号） |

### 数据更新
- 热门数据：每日爬取
- 深度分析：每周聚合
- 缓存 TTL：24 小时

---

## 技术架构

### 文件结构
```
trend-insight/
├── skill.md              # Skill 入口 prompt（核心）
├── crawler/              # 爬虫脚本目录
│   ├── zhihu.py          # 知乎爬虫
│   ├── 36kr.py           # 36kr 爬虫
│   ├── product_hunt.py  # Product Hunt
│   ├── hacker_news.py   # Hacker News
│   └── ...
├── prompts/
│   ├── analysis.md       # 分析报告 prompt
│   ├── discovery.md      # 热点发现 prompt
│   └── compare.md        # 对比分析 prompt
└── config.json           # 数据源配置
```

### 架构原则
- **无状态设计**：Skill 本身不存储数据，每次执行由 Agent 决定调用哪个脚本
- Skill 提供纯 prompt，指引 Agent 如何执行
- 爬虫独立脚本，输出统一 JSONL 格式

### 爬虫输出格式
```json
{"platform": "zhihu", "keyword": "电商出海", "score": 8.5, "trend": "+15%", "posts": 234, "hot_posts": [...]}
```

### 技术选型
- **爬虫**：Python + Playwright（处理 JS 渲染页面）
- **存储**：SQLite（轻量、零依赖）
- **分析**：Claude API（GPT-4o / Claude Sonnet）

---

## 报告 Prompt 设计

### Analysis Prompt
```
你是专业市场分析师。严格按以下格式输出 JSON：

{
  "query": "用户查询",
  "hot_score": 1-10,
  "trend_direction": "↑/↓/→",
  "trend_percentage": "+/-%",
  "top_trends": [
    {
      "rank": 1,
      "title": "趋势标题",
      "description": "一句话描述",
      "data_source": "数据来源",
      "confidence": 0.0-1.0
    }
  ],
  "opportunities": ["切入角度1", "切入角度2"],
  "risks": ["风险1", "风险2"],
  "data_summary": {
    "sources_consulted": ["平台列表"],
    "total_data_points": 数量
  }
}
```

### Discovery Prompt
```
你是 AI 趋势顾问。基于以下数据，生成"今日热榜"和个性化推荐：

{
  "hot_list": {
    "tech": [{"rank": 1, "topic": "话题", "score": 8.5, "trend": "+12%"}],
    "business": [...],
    "culture": [...]
  },
  "personalized_recommendations": [
    {
      "topic": "推荐话题",
      "reason": "为什么推荐给你",
      "difficulty": "🟢/🟡/🔴",
      "fit_score": 8.5
    }
  ]
}
```

---

## 输出示例

```
> /trend 电商出海

## 📊 趋势分析报告：电商出海

**热度评分：8.2/10** ↑ 较上月 +15%

### 🔥 关键趋势 Top 3
1. **东南亚市场持续升温** ...（数据来源：36kr 2024-Q1）
2. **AI 选品工具爆发** ...（数据来源：Product Hunt）
3. **DTC 品牌出圈** ...（数据来源：TechCrunch）

### 💡 机会切入
- ...

### ⚠️ 风险提示
- ...

**数据来源**：知乎(127条)、36kr(89条)、掘金(234条)、Product Hunt(56条)、Hacker News(43条)
**生成时间**：2024-03-15 14:32

---

> /trend 今天什么最火

## 🔥 今日热榜 2024-03-15

### 科技
1. 🏆 AI Agent 工具 — 热度 9.1 ↑12%
2. 🥈 具身智能 — 热度 8.7 ↑8%
3. 🥉 端侧 AI — 热度 8.3 ↑15%

### 商业
1. 🏆 电商出海 — 热度 8.9 ↑20%
2. 🥈 出境游复苏 — 热度 7.8 ↑5%
...

### 💡 AI 推荐
基于你的背景（供应链背景），建议关注：
- 「供应链 AI」热度上升中，目前切入难度：🟡 中等
- 「B2B SaaS」稳定增长，适合长期布局
```

---

## 开发优先级

### Phase 1：MVP（1-2周）
- skill.md 核心框架
- 爬虫：36kr、Product Hunt、Hacker News（静态/API，优先级最高）
- prompts：analysis + discovery
- 端到端打通

### Phase 2：扩展（2-4周）
- 爬虫：知乎、稀土掘金
- 小红书探索（反爬方案）
- 对比分析功能

### Phase 3：增长
- Twitter/X 接入
- TechCrunch 接入
- 发布到 Skill 市场
- 收集用户反馈持续迭代

---

## 风险与应对

| 风险 | 应对 |
|------|------|
| 爬虫被封 | 降级到官方 API，减小请求频率 |
| 数据质量差 | prompt 中加入数据可信度评估 |
| Skill 市场审核 | 遵守 Claude Code 规范，不做投资建议 |
| 幻觉 | 报告必须注明数据来源，confidence < 0.7 时警告 |
