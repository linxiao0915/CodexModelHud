// 职责：定义 Codex 会话模型监控的不可变快照数据、最近响应轨迹与状态告警等级。
// 主要组成：HudStatusLevel 枚举、CodexStepRecord 类与 CodexUsageSnapshot 类。

using System;
using System.Collections.Generic;
using System.Text;

namespace CodexModelHud.Models
{
    /// <summary>
    /// 悬浮监视条的状态告警等级。
    /// </summary>
    public enum HudStatusLevel
    {
        /// <summary>尚无可用会话数据。</summary>
        Idle = 0,
        /// <summary>命中目标高配模型且推理档位正常。</summary>
        Normal = 1,
        /// <summary>模型匹配但推理档位偏低或思考 token 偏少。</summary>
        Warning = 2,
        /// <summary>实际命中了非预期的低配或其他模型。</summary>
        Alert = 3
    }

    /// <summary>
    /// 表示单次接口响应的简化轨迹记录。
    /// </summary>
    public sealed class CodexStepRecord
    {
        /// <summary>获取该次响应的 UTC 时间戳。</summary>
        public DateTime? TimestampUtc { get; }

        /// <summary>获取该次响应返回的实际模型名称。</summary>
        public string Model { get; }

        /// <summary>获取该次响应对应的推理档位。</summary>
        public string Effort { get; }

        /// <summary>获取该单步思考 token 数。</summary>
        public long StepReasoningTokens { get; }

        /// <summary>获取该单步输出 token 数。</summary>
        public long StepOutputTokens { get; }

        /// <summary>获取截止该步的本轮累计思考 token 数。</summary>
        public long TurnReasoningTokens { get; }

        /// <summary>获取截止该步的本轮累计输出 token 数。</summary>
        public long TurnOutputTokens { get; }

        /// <summary>获取该步上下文输入 token 数。</summary>
        public long ContextInputTokens { get; }

        /// <summary>获取该步缓存命中百分比（0~100）。</summary>
        public int CacheHitPercent { get; }

        /// <summary>获取该步响应标识。</summary>
        public string ResponseId { get; }

        /// <summary>
        /// 初始化一条不可变的单步响应记录。
        /// </summary>
        public CodexStepRecord(
            DateTime? timestampUtc,
            string model,
            string effort,
            long stepReasoningTokens,
            long stepOutputTokens,
            long turnReasoningTokens,
            long turnOutputTokens,
            long contextInputTokens,
            int cacheHitPercent,
            string responseId)
        {
            TimestampUtc = timestampUtc;
            Model = model ?? string.Empty;
            Effort = effort ?? string.Empty;
            StepReasoningTokens = stepReasoningTokens;
            StepOutputTokens = stepOutputTokens;
            TurnReasoningTokens = turnReasoningTokens;
            TurnOutputTokens = turnOutputTokens;
            ContextInputTokens = contextInputTokens;
            CacheHitPercent = cacheHitPercent;
            ResponseId = responseId ?? string.Empty;
        }
    }

    /// <summary>
    /// 表示从 Codex rollout 日志解析出的单次快照数据。
    /// </summary>
    public sealed class CodexUsageSnapshot
    {
        private static readonly CodexStepRecord[] EmptySteps = new CodexStepRecord[0];

        /// <summary>获取当前跟踪的 rollout 文件完整路径。</summary>
        public string SessionFilePath { get; }

        /// <summary>获取当前跟踪的 rollout 文件名。</summary>
        public string SessionFileName { get; }

        /// <summary>获取最近一次接口响应返回的实际模型名称（无响应时回退到配置模型）。</summary>
        public string Model { get; }

        /// <summary>获取最近一次回合上下文或线程设置中配置的模型名称。</summary>
        public string ConfiguredModel { get; }

        /// <summary>获取最近一次回合生效的推理强度档位。</summary>
        public string Effort { get; }

        /// <summary>获取最近一次线程设置的服务层级。</summary>
        public string ServiceTier { get; }

        /// <summary>获取最近单步请求的思考 token 数。</summary>
        public long LastStepReasoningTokens { get; }

        /// <summary>获取最近单步请求的输出 token 数。</summary>
        public long LastStepOutputTokens { get; }

        /// <summary>获取当前回合累计的思考 token 数。</summary>
        public long TurnReasoningTokens { get; }

        /// <summary>获取当前回合累计的输出 token 数。</summary>
        public long TurnOutputTokens { get; }

        /// <summary>获取最近一次请求的上下文输入 token 数。</summary>
        public long ContextInputTokens { get; }

        /// <summary>获取最近一次请求的缓存命中输入 token 数。</summary>
        public long CachedInputTokens { get; }

        /// <summary>获取最近一次请求的响应标识。</summary>
        public string LastResponseId { get; }

        /// <summary>获取最近一条有效记录的 UTC 时间戳。</summary>
        public DateTime? LastTimestampUtc { get; }

        /// <summary>获取告警状态等级。</summary>
        public HudStatusLevel StatusLevel { get; }

        /// <summary>获取告警或状态简短说明。</summary>
        public string StatusSummary { get; }

        /// <summary>获取最近最多 5 次响应轨迹（最新在前）。</summary>
        public IReadOnlyList<CodexStepRecord> RecentSteps { get; }

        /// <summary>
        /// 获取最近一次请求的缓存命中百分比（0~100）。
        /// </summary>
        public int CacheHitPercent => CalcPercent(CachedInputTokens, ContextInputTokens);

        /// <summary>
        /// 获取当前回合思考 token 占（思考 + 输出）总量的百分比（0~100）。
        /// </summary>
        public int ReasoningRatioPercent => CalcPercent(TurnReasoningTokens, TurnReasoningTokens + TurnOutputTokens);

        /// <summary>
        /// 初始化一条不可变的 Codex 用量快照。
        /// </summary>
        public CodexUsageSnapshot(
            string sessionFilePath,
            string sessionFileName,
            string model,
            string configuredModel,
            string effort,
            string serviceTier,
            long lastStepReasoningTokens,
            long lastStepOutputTokens,
            long turnReasoningTokens,
            long turnOutputTokens,
            long contextInputTokens,
            long cachedInputTokens,
            string lastResponseId,
            DateTime? lastTimestampUtc,
            HudStatusLevel statusLevel,
            string statusSummary,
            IReadOnlyList<CodexStepRecord> recentSteps = null)
        {
            SessionFilePath = sessionFilePath ?? string.Empty;
            SessionFileName = sessionFileName ?? string.Empty;
            Model = model ?? string.Empty;
            ConfiguredModel = configuredModel ?? string.Empty;
            Effort = effort ?? string.Empty;
            ServiceTier = serviceTier ?? string.Empty;
            LastStepReasoningTokens = lastStepReasoningTokens;
            LastStepOutputTokens = lastStepOutputTokens;
            TurnReasoningTokens = turnReasoningTokens;
            TurnOutputTokens = turnOutputTokens;
            ContextInputTokens = contextInputTokens;
            CachedInputTokens = cachedInputTokens;
            LastResponseId = lastResponseId ?? string.Empty;
            LastTimestampUtc = lastTimestampUtc;
            StatusLevel = statusLevel;
            StatusSummary = statusSummary ?? string.Empty;
            RecentSteps = recentSteps ?? EmptySteps;
        }

        /// <summary>
        /// 创建空状态快照。
        /// </summary>
        /// <param name="message">空状态提示文案。</param>
        /// <returns>Idle 等级的空快照。</returns>
        public static CodexUsageSnapshot CreateIdle(string message)
        {
            return new CodexUsageSnapshot(
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                0,
                0,
                0,
                0,
                0,
                0,
                string.Empty,
                null,
                HudStatusLevel.Idle,
                message,
                EmptySteps);
        }

        /// <summary>
        /// 获取简短中文状态徽章文案。
        /// </summary>
        public string GetStatusBadgeText()
        {
            switch (StatusLevel)
            {
                case HudStatusLevel.Normal:
                    return "正常";
                case HudStatusLevel.Warning:
                    return "偏低";
                case HudStatusLevel.Alert:
                    return "切模";
                default:
                    return "等待";
            }
        }

        /// <summary>
        /// 获取主模型显示文本；配置模型与实际命中不一致时附加标注。
        /// </summary>
        public string GetModelDisplayText()
        {
            if (StatusLevel == HudStatusLevel.Idle || string.IsNullOrWhiteSpace(Model))
            {
                return "Codex";
            }

            if (!string.IsNullOrWhiteSpace(ConfiguredModel)
                && !string.Equals(ConfiguredModel, Model, StringComparison.OrdinalIgnoreCase))
            {
                return string.Format("{0} (配:{1})", Model, ConfiguredModel);
            }

            return Model;
        }

        /// <summary>
        /// 获取顶部栏带标签的清晰分段指标文本。
        /// </summary>
        public string GetMetricsSummaryText()
        {
            if (StatusLevel == HudStatusLevel.Idle || string.IsNullOrWhiteSpace(Model))
            {
                return string.IsNullOrWhiteSpace(StatusSummary) ? "等待主会话日志" : StatusSummary;
            }

            string effortText = string.IsNullOrWhiteSpace(Effort) ? "?" : Effort;
            string tierText = string.IsNullOrWhiteSpace(ServiceTier) ? string.Empty : " (" + ServiceTier + ")";
            string timeText = LastTimestampUtc.HasValue
                ? LastTimestampUtc.Value.ToLocalTime().ToString("HH:mm:ss")
                : "--:--:--";

            return string.Format(
                "档位: {0}{1}  |  思考/输出: {2:N0} / {3:N0}  |  上下文: {4} ({5}%缓存)  |  {6}",
                effortText,
                tierText,
                TurnReasoningTokens,
                TurnOutputTokens,
                FormatCompactTokens(ContextInputTokens),
                CacheHitPercent,
                timeText);
        }

        /// <summary>
        /// 生成悬浮条单行展示文本（供自检与摘要输出）。
        /// </summary>
        public string BuildBannerText()
        {
            return string.Format("[{0}] {1}  |  {2}", GetStatusBadgeText(), GetModelDisplayText(), GetMetricsSummaryText());
        }

        /// <summary>
        /// 生成展开深色详情卡片的清晰分段多行文本。
        /// </summary>
        public string BuildDetailsText()
        {
            var sb = new StringBuilder();
            if (StatusLevel == HudStatusLevel.Idle || string.IsNullOrWhiteSpace(Model))
            {
                sb.AppendLine("状态：" + (string.IsNullOrWhiteSpace(StatusSummary) ? "等待主会话日志" : StatusSummary));
                sb.Append("提示：打开 Codex 对话后会自动读取最新主会话。");
                return sb.ToString();
            }

            string effortText = string.IsNullOrWhiteSpace(Effort) ? "-" : Effort;
            string tierText = string.IsNullOrWhiteSpace(ServiceTier) ? "-" : ServiceTier;
            string cfgText = string.IsNullOrWhiteSpace(ConfiguredModel) ? "-" : ConfiguredModel;
            string timeText = LastTimestampUtc.HasValue
                ? LastTimestampUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")
                : "-";
            string respShort = ShortenId(LastResponseId, 26);

            sb.AppendLine("状态判定：" + StatusSummary);
            sb.AppendLine(string.Format("命中 / 配置：{0}  /  {1}", Model, cfgText));
            sb.AppendLine(string.Format("档位 / 层级：{0}  /  {1}", effortText, tierText));
            sb.AppendLine(string.Format("本轮思考 / 输出：{0:N0} / {1:N0} tok（思考占比 {2}%）", TurnReasoningTokens, TurnOutputTokens, ReasoningRatioPercent));
            sb.AppendLine(string.Format("单步思考 / 输出：{0:N0} / {1:N0} tok", LastStepReasoningTokens, LastStepOutputTokens));
            sb.AppendLine(string.Format("上下文 / 缓存：{0:N0} / {1:N0} tok（命中 {2}%）", ContextInputTokens, CachedInputTokens, CacheHitPercent));
            sb.AppendLine(string.Format("更新时间：{0}    响应：{1}", timeText, respShort));
            sb.AppendLine("会话文件：" + (string.IsNullOrEmpty(SessionFileName) ? "-" : SessionFileName));

            if (RecentSteps.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("── 最近 " + RecentSteps.Count + " 次响应轨迹（最新在前）──");
                foreach (CodexStepRecord step in RecentSteps)
                {
                    string stTime = step.TimestampUtc.HasValue
                        ? step.TimestampUtc.Value.ToLocalTime().ToString("HH:mm:ss")
                        : "--:--:--";
                    string stEffort = string.IsNullOrWhiteSpace(step.Effort) ? "?" : step.Effort;
                    sb.AppendLine(string.Format(
                        "{0}  {1}  [{2}]  单步 {3:N0}/{4:N0}  本轮 {5:N0}/{6:N0}  Ctx {7} ({8}%)",
                        stTime,
                        step.Model,
                        stEffort,
                        step.StepReasoningTokens,
                        step.StepOutputTokens,
                        step.TurnReasoningTokens,
                        step.TurnOutputTokens,
                        FormatCompactTokens(step.ContextInputTokens),
                        step.CacheHitPercent));
                }
            }

            return sb.ToString().TrimEnd();
        }

        /// <summary>
        /// 计算整数百分比（0~100）。
        /// </summary>
        public static int CalcPercent(long numerator, long denominator)
        {
            if (denominator <= 0)
            {
                return 0;
            }
            double ratio = (double)numerator * 100.0 / denominator;
            if (ratio < 0) return 0;
            if (ratio > 100) return 100;
            return (int)Math.Round(ratio);
        }

        private static string FormatCompactTokens(long value)
        {
            if (value >= 1000000)
            {
                return (value / 1000000.0).ToString("0.0") + "M";
            }
            if (value >= 1000)
            {
                return Math.Round(value / 1000.0).ToString("0") + "K";
            }
            return value.ToString("0");
        }

        private static string ShortenId(string id, int maxLen)
        {
            if (string.IsNullOrEmpty(id))
            {
                return "-";
            }
            if (id.Length <= maxLen)
            {
                return id;
            }
            return id.Substring(0, maxLen) + "...";
        }
    }
}
