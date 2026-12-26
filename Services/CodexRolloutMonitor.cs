// 职责：只读增量监听 Codex sessions 目录下的 rollout JSONL 文件，提取最新主会话的模型、档位、token 与最近 5 次响应轨迹。
// 主要组成：CodexRolloutMonitor 类（目录快速扫描、增量行解析、告警等级判定）。

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using CodexModelHud.Models;

namespace CodexModelHud.Services
{
    /// <summary>
    /// 只读增量解析 Codex 本地 rollout 会话日志的监视器。
    /// </summary>
    public sealed class CodexRolloutMonitor
    {
        private const int MaxDateDirsToScan = 15;
        private const int MaxCandidatesToInspect = 8;
        private const int MaxRecentSteps = 5;
        private const long HeaderInspectBytes = 65536;
        private const long TailInspectBytes = 262144;

        private readonly string _sessionsRoot;
        private readonly JavaScriptSerializer _serializer;
        private readonly Dictionary<string, AutoReviewCacheEntry> _autoReviewCache;
        private readonly Queue<CodexStepRecord> _recentSteps;

        private string _currentFilePath;
        private long _lastOffset;
        private CodexUsageSnapshot _cachedSnapshot;

        private string _lastTurnModel;
        private string _lastEffort;
        private string _lastServiceTier;
        private string _lastRespModel;
        private string _lastResponseId;
        private long _lastStepReasoning;
        private long _lastStepOutput;
        private long _turnReasoning;
        private long _turnOutput;
        private long _contextInput;
        private long _cachedInput;
        private DateTime? _lastTimestampUtc;

        /// <summary>
        /// 获取当前监听的 sessions 根目录路径。
        /// </summary>
        public string SessionsRoot => _sessionsRoot;

        /// <summary>
        /// 初始化监视器。
        /// </summary>
        /// <param name="sessionsRoot">Codex sessions 根目录，为 null 或空时默认使用 %USERPROFILE%\.codex\sessions。</param>
        public CodexRolloutMonitor(string sessionsRoot = null)
        {
            if (string.IsNullOrWhiteSpace(sessionsRoot))
            {
                string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                _sessionsRoot = Path.Combine(userProfile, ".codex", "sessions");
            }
            else
            {
                _sessionsRoot = sessionsRoot;
            }

            _serializer = new JavaScriptSerializer
            {
                MaxJsonLength = int.MaxValue
            };
            _autoReviewCache = new Dictionary<string, AutoReviewCacheEntry>(StringComparer.OrdinalIgnoreCase);
            _recentSteps = new Queue<CodexStepRecord>(MaxRecentSteps + 1);
            _cachedSnapshot = CodexUsageSnapshot.CreateIdle("等待 Codex 会话日志");
        }

        /// <summary>
        /// 刷新并返回最新的主会话模型快照。无文件变化时直接返回缓存（零文件读取）。
        /// </summary>
        /// <returns>最新解析到的不可变快照。</returns>
        public CodexUsageSnapshot Refresh()
        {
            if (!Directory.Exists(_sessionsRoot))
            {
                ResetState();
                _cachedSnapshot = CodexUsageSnapshot.CreateIdle("未找到 sessions 目录");
                return _cachedSnapshot;
            }

            string targetPath = FindLatestMainSessionFile();
            if (string.IsNullOrEmpty(targetPath))
            {
                ResetState();
                _cachedSnapshot = CodexUsageSnapshot.CreateIdle("等待主会话日志");
                return _cachedSnapshot;
            }

            FileInfo info;
            try
            {
                info = new FileInfo(targetPath);
                if (!info.Exists)
                {
                    return _cachedSnapshot;
                }
            }
            catch (IOException)
            {
                return _cachedSnapshot;
            }
            catch (UnauthorizedAccessException)
            {
                return _cachedSnapshot;
            }

            if (string.Equals(_currentFilePath, targetPath, StringComparison.OrdinalIgnoreCase)
                && info.Length == _lastOffset
                && _cachedSnapshot != null)
            {
                return _cachedSnapshot;
            }

            bool isReset = !string.Equals(_currentFilePath, targetPath, StringComparison.OrdinalIgnoreCase)
                || info.Length < _lastOffset;

            if (isReset)
            {
                ResetState();
                _currentFilePath = targetPath;
            }

            ReadIncremental(targetPath);
            _cachedSnapshot = BuildSnapshot(targetPath);
            return _cachedSnapshot;
        }

        private void ResetState()
        {
            _currentFilePath = null;
            _lastOffset = 0;
            _lastTurnModel = string.Empty;
            _lastEffort = string.Empty;
            _lastServiceTier = string.Empty;
            _lastRespModel = string.Empty;
            _lastResponseId = string.Empty;
            _lastStepReasoning = 0;
            _lastStepOutput = 0;
            _turnReasoning = 0;
            _turnOutput = 0;
            _contextInput = 0;
            _cachedInput = 0;
            _lastTimestampUtc = null;
            _recentSteps.Clear();
        }

        private string FindLatestMainSessionFile()
        {
            List<FileInfo> candidates = CollectRecentCandidates();
            if (candidates.Count == 0)
            {
                return null;
            }

            string fallback = candidates[0].FullName;
            foreach (FileInfo fi in candidates)
            {
                if (!IsAutoReviewOnlySession(fi))
                {
                    return fi.FullName;
                }
            }
            return fallback;
        }

        private List<FileInfo> CollectRecentCandidates()
        {
            var result = new List<FileInfo>();
            var dayDirs = EnumerateRecentDayDirectories();
            foreach (string dayDir in dayDirs)
            {
                try
                {
                    var files = new DirectoryInfo(dayDir).GetFiles("rollout-*.jsonl", SearchOption.TopDirectoryOnly);
                    if (files.Length == 0)
                    {
                        continue;
                    }
                    result.AddRange(files);
                    if (result.Count >= MaxCandidatesToInspect * 4)
                    {
                        break;
                    }
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }

            return result
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .Take(MaxCandidatesToInspect)
                .ToList();
        }

        private List<string> EnumerateRecentDayDirectories()
        {
            var dayDirs = new List<string>();
            try
            {
                var years = Directory.GetDirectories(_sessionsRoot).OrderByDescending(Path.GetFileName);
                foreach (string year in years)
                {
                    var months = Directory.GetDirectories(year).OrderByDescending(Path.GetFileName);
                    foreach (string month in months)
                    {
                        var days = Directory.GetDirectories(month).OrderByDescending(Path.GetFileName);
                        foreach (string day in days)
                        {
                            dayDirs.Add(day);
                            if (dayDirs.Count >= MaxDateDirsToScan)
                            {
                                return dayDirs;
                            }
                        }
                    }
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }

            return dayDirs;
        }

        private bool IsAutoReviewOnlySession(FileInfo fi)
        {
            AutoReviewCacheEntry cached;
            if (_autoReviewCache.TryGetValue(fi.FullName, out cached)
                && cached.Length == fi.Length
                && cached.LastWriteTimeUtc == fi.LastWriteTimeUtc)
            {
                return cached.IsAutoReviewOnly;
            }

            bool isAutoReview = false;
            try
            {
                using (var fs = new FileStream(fi.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    string headText = ReadChunk(fs, 0, HeaderInspectBytes);
                    string tailText = fs.Length > HeaderInspectBytes
                        ? ReadChunk(fs, Math.Max(0, fs.Length - TailInspectBytes), TailInspectBytes)
                        : string.Empty;

                    string combined = headText + "\n" + tailText;
                    bool hasGuardian = combined.IndexOf("codex-auto-review", StringComparison.OrdinalIgnoreCase) >= 0
                        || combined.IndexOf("\"guardian\"", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool hasPrimaryModel = combined.IndexOf("\"gpt-", StringComparison.OrdinalIgnoreCase) >= 0;
                    isAutoReview = hasGuardian && !hasPrimaryModel;
                }
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }

            _autoReviewCache[fi.FullName] = new AutoReviewCacheEntry
            {
                Length = fi.Length,
                LastWriteTimeUtc = fi.LastWriteTimeUtc,
                IsAutoReviewOnly = isAutoReview
            };
            return isAutoReview;
        }

        private static string ReadChunk(FileStream fs, long offset, long maxBytes)
        {
            if (fs.Length <= 0 || offset >= fs.Length)
            {
                return string.Empty;
            }

            long toRead = Math.Min(maxBytes, fs.Length - offset);
            byte[] buffer = new byte[toRead];
            fs.Seek(offset, SeekOrigin.Begin);
            int read = fs.Read(buffer, 0, buffer.Length);
            if (read <= 0)
            {
                return string.Empty;
            }
            return Encoding.UTF8.GetString(buffer, 0, read);
        }

        private void ReadIncremental(string filePath)
        {
            try
            {
                using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (_lastOffset > fs.Length)
                    {
                        _lastOffset = 0;
                    }

                    fs.Seek(_lastOffset, SeekOrigin.Begin);
                    long remaining = fs.Length - _lastOffset;
                    if (remaining <= 0)
                    {
                        return;
                    }

                    var lineBuffer = new MemoryStream();
                    byte[] chunk = new byte[65536];
                    long processedEnd = _lastOffset;
                    long streamPos = _lastOffset;

                    int bytesRead;
                    while ((bytesRead = fs.Read(chunk, 0, chunk.Length)) > 0)
                    {
                        int segmentStart = 0;
                        for (int i = 0; i < bytesRead; i++)
                        {
                            if (chunk[i] == (byte)'\n')
                            {
                                int segLen = i - segmentStart;
                                if (segLen > 0)
                                {
                                    lineBuffer.Write(chunk, segmentStart, segLen);
                                }

                                string line = Encoding.UTF8.GetString(lineBuffer.ToArray()).TrimEnd('\r');
                                lineBuffer.SetLength(0);
                                ParseLine(line);

                                processedEnd = streamPos + i + 1;
                                segmentStart = i + 1;
                            }
                        }

                        if (segmentStart < bytesRead)
                        {
                            lineBuffer.Write(chunk, segmentStart, bytesRead - segmentStart);
                        }
                        streamPos += bytesRead;
                    }

                    _lastOffset = processedEnd;
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private void ParseLine(string line)
        {
            if (string.IsNullOrEmpty(line))
            {
                return;
            }

            bool isTurnContext = line.IndexOf("\"turn_context\"", StringComparison.Ordinal) >= 0;
            bool isTokenUsage = line.IndexOf("\"token_usage_record\"", StringComparison.Ordinal) >= 0;
            bool isSettingsApplied = line.IndexOf("\"thread_settings_applied\"", StringComparison.Ordinal) >= 0;
            if (!isTurnContext && !isTokenUsage && !isSettingsApplied)
            {
                return;
            }

            Dictionary<string, object> root;
            try
            {
                root = _serializer.Deserialize<Dictionary<string, object>>(line);
            }
            catch (ArgumentException)
            {
                return;
            }
            catch (InvalidOperationException)
            {
                return;
            }

            if (root == null)
            {
                return;
            }

            string type = GetString(root, "type");
            var payload = GetDict(root, "payload");
            if (payload == null)
            {
                return;
            }

            DateTime? tsUtc = ParseTimestampUtc(GetString(root, "timestamp"));

            if (string.Equals(type, "turn_context", StringComparison.Ordinal))
            {
                string model = GetString(payload, "model");
                string effort = GetString(payload, "effort");
                string serviceTier = GetString(payload, "service_tier");
                if (!string.IsNullOrEmpty(model)) _lastTurnModel = model;
                if (!string.IsNullOrEmpty(effort)) _lastEffort = effort;
                if (!string.IsNullOrEmpty(serviceTier)) _lastServiceTier = serviceTier;
                if (tsUtc.HasValue) _lastTimestampUtc = tsUtc;
                return;
            }

            if (string.Equals(type, "event_msg", StringComparison.Ordinal)
                && string.Equals(GetString(payload, "type"), "thread_settings_applied", StringComparison.Ordinal))
            {
                var settings = GetDict(payload, "thread_settings");
                if (settings != null)
                {
                    string model = GetString(settings, "model");
                    string serviceTier = GetString(settings, "service_tier");
                    if (!string.IsNullOrEmpty(model)) _lastTurnModel = model;
                    if (!string.IsNullOrEmpty(serviceTier)) _lastServiceTier = serviceTier;
                }
                if (tsUtc.HasValue) _lastTimestampUtc = tsUtc;
                return;
            }

            if (string.Equals(type, "token_usage_record", StringComparison.Ordinal))
            {
                string respModel = GetString(payload, "model");
                if (!string.IsNullOrEmpty(respModel))
                {
                    _lastRespModel = respModel;
                }

                string respId = GetString(payload, "response_id");
                if (!string.IsNullOrEmpty(respId))
                {
                    _lastResponseId = respId;
                }

                var usage = GetDict(payload, "usage");
                if (usage != null)
                {
                    _lastStepReasoning = GetLong(usage, "reasoning_output_tokens");
                    _lastStepOutput = GetLong(usage, "output_tokens");
                    _contextInput = GetLong(usage, "input_tokens");
                    _cachedInput = GetLong(usage, "cached_input_tokens");
                }

                var turnUsage = GetDict(payload, "turn_token_usage");
                if (turnUsage != null)
                {
                    _turnReasoning = GetLong(turnUsage, "reasoning_output_tokens");
                    _turnOutput = GetLong(turnUsage, "output_tokens");
                }
                else
                {
                    _turnReasoning = _lastStepReasoning;
                    _turnOutput = _lastStepOutput;
                }

                if (tsUtc.HasValue) _lastTimestampUtc = tsUtc;

                string stepModel = !string.IsNullOrEmpty(respModel) ? respModel : _lastTurnModel;
                _recentSteps.Enqueue(new CodexStepRecord(
                    tsUtc,
                    stepModel,
                    _lastEffort,
                    _lastStepReasoning,
                    _lastStepOutput,
                    _turnReasoning,
                    _turnOutput,
                    _contextInput,
                    CodexUsageSnapshot.CalcPercent(_cachedInput, _contextInput),
                    respId));

                while (_recentSteps.Count > MaxRecentSteps)
                {
                    _recentSteps.Dequeue();
                }
            }
        }

        private CodexUsageSnapshot BuildSnapshot(string filePath)
        {
            string effectiveModel = !string.IsNullOrEmpty(_lastRespModel) ? _lastRespModel : _lastTurnModel;
            string configuredModel = _lastTurnModel;
            string effort = _lastEffort;

            HudStatusLevel level;
            string summary;
            EvaluateStatus(effectiveModel, effort, _turnReasoning, _turnOutput, out level, out summary);

            var stepsNewestFirst = _recentSteps.Reverse().ToList();

            return new CodexUsageSnapshot(
                filePath,
                Path.GetFileName(filePath),
                effectiveModel,
                configuredModel,
                effort,
                _lastServiceTier,
                _lastStepReasoning,
                _lastStepOutput,
                _turnReasoning,
                _turnOutput,
                _contextInput,
                _cachedInput,
                _lastResponseId,
                _lastTimestampUtc,
                level,
                summary,
                stepsNewestFirst);
        }

        private static void EvaluateStatus(
            string model,
            string effort,
            long turnReasoning,
            long turnOutput,
            out HudStatusLevel level,
            out string summary)
        {
            if (string.IsNullOrWhiteSpace(model))
            {
                level = HudStatusLevel.Idle;
                summary = "会话尚未产生模型记录";
                return;
            }

            if (!model.StartsWith("gpt-6.3", StringComparison.OrdinalIgnoreCase))
            {
                level = HudStatusLevel.Alert;
                summary = "命中非 6.3 模型（" + model + "）";
                return;
            }

            string normalizedEffort = (effort ?? string.Empty).Trim().ToLowerInvariant();
            if (normalizedEffort == "medium" || normalizedEffort == "low")
            {
                level = HudStatusLevel.Warning;
                summary = "推理档位偏低（" + effort + "）";
                return;
            }

            bool isHighEffort = normalizedEffort == "high"
                || normalizedEffort == "xhigh"
                || normalizedEffort == "ultra"
                || normalizedEffort == "max"
                || normalizedEffort == "persistent";
            if (isHighEffort && turnOutput > 100 && turnReasoning < 50)
            {
                level = HudStatusLevel.Warning;
                summary = "高档位下思考 token 偏低";
                return;
            }

            level = HudStatusLevel.Normal;
            summary = "正常（6.3 目标模型）";
        }

        private static Dictionary<string, object> GetDict(Dictionary<string, object> source, string key)
        {
            object value;
            if (source.TryGetValue(key, out value))
            {
                return value as Dictionary<string, object>;
            }
            return null;
        }

        private static string GetString(Dictionary<string, object> source, string key)
        {
            object value;
            if (source.TryGetValue(key, out value) && value != null)
            {
                return Convert.ToString(value, CultureInfo.InvariantCulture);
            }
            return string.Empty;
        }

        private static long GetLong(Dictionary<string, object> source, string key)
        {
            object value;
            if (!source.TryGetValue(key, out value) || value == null)
            {
                return 0;
            }
            try
            {
                return Convert.ToInt64(value, CultureInfo.InvariantCulture);
            }
            catch (FormatException)
            {
                return 0;
            }
            catch (OverflowException)
            {
                return 0;
            }
        }

        private static DateTime? ParseTimestampUtc(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }
            DateTime dt;
            if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out dt))
            {
                return dt;
            }
            return null;
        }

        private sealed class AutoReviewCacheEntry
        {
            public long Length { get; set; }
            public DateTime LastWriteTimeUtc { get; set; }
            public bool IsAutoReviewOnly { get; set; }
        }
    }
}
