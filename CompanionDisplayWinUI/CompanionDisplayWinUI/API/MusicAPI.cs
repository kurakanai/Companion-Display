using CompanionDisplayWinUI.API.PerformanceHelpers;
using CompanionDisplayWinUI.ClassImplementations;
using CompanionDisplayWinUI.Objects;
using Microsoft.UI.Xaml;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Web;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace CompanionDisplayWinUI.API
{
    static partial class MusicAPI
    {
        public static event CommonlyAccessedInstances.HandleEventsWithNoArgs CallInfoUpdate, CallTimingUpdate, CallLyricUpdate, CallCoverUpdate;
        private static GlobalSystemMediaTransportControlsSessionManager sessionManager;
        public static GlobalSystemMediaTransportControlsSessionPlaybackInfo playbackInfo;
        public static GlobalSystemMediaTransportControlsSessionMediaProperties sessionMediaProperties;
        public static GlobalSystemMediaTransportControlsSessionTimelineProperties timelineProperties;
        public static SongObject currentSong = new();
        private static TimeSpan songElapsed, songEnd;
        public static string currentLyric;
        private static double songEndMs;
        public static string songElapsedFormatted, songEndFormatted;
        public static double songProgress;
        public static int currentLyricIndex;
        private static HttpClient httpWrapper;
        private static readonly SemaphoreSlim semaphore = new(1);
        #nullable enable
        public static GlobalSystemMediaTransportControlsSession? currentSession;
        #nullable disable
        static MusicAPI()
        {
            // Pass onto second thread
            Thread thread = new(StartThread);
            thread.Start();
        }
        private static void StartThread()
        {
            httpWrapper = new(new SocketsHttpHandler() { ConnectTimeout = TimeSpan.FromSeconds(2.0), KeepAlivePingTimeout = TimeSpan.FromSeconds(5.0), EnableMultipleHttp2Connections = false });
            httpWrapper.DefaultRequestHeaders.Add("User-Agent", $"Companion Display {Globals.Version} (https://github.com/kurakanai/Companion-Display)");
            InitializeLocalMedia();
        }
        private async static void InitializeLocalMedia()
        {
            progressSmoother.Start();
            callerTimer.Elapsed += CallTimeUpdate;
            callerTimer.Start();
            sessionManager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            sessionManager.SessionsChanged += UpdateSessions;
            UpdateSessions(sessionManager, null);
        }

        private static void CallTimeUpdate(object sender, ElapsedEventArgs e)
        {
            ActuallyUpdateTiming();
        }

        private static async void UpdateSessions(GlobalSystemMediaTransportControlsSessionManager sender, SessionsChangedEventArgs args)
        {
            try
            {
                var newSession = sender.GetCurrentSession();
                if (Equals(currentSession, newSession))
                    return;

                if (currentSession != null)
                {
                    currentSession.MediaPropertiesChanged -= UpdateInfo;
                    currentSession.TimelinePropertiesChanged -= UpdateTiming;
                    currentSession.PlaybackInfoChanged -= CheckStatus;
                }

                currentSession = newSession;

                if (currentSession != null)
                {
                    currentSession.MediaPropertiesChanged += UpdateInfo;
                    currentSession.TimelinePropertiesChanged += UpdateTiming;
                    currentSession.PlaybackInfoChanged += CheckStatus;
                    playbackInfo = currentSession.GetPlaybackInfo();
                    currentSong = new();
                    await Task.Run(() =>
                    {
                        UpdateInfo(currentSession, null);
                        UpdateTiming(currentSession, null);
                    });
                }
            }
            catch
            {
            }
        }
        private static readonly Stopwatch progressSmoother = new();
        private static double syncOffset = 0;
        public static double SongElapsedMs()
        {
            return progressSmoother.Elapsed.TotalMilliseconds + syncOffset;
        }
        private static async void UpdateInfo(GlobalSystemMediaTransportControlsSession sender, MediaPropertiesChangedEventArgs args)
        {
            if (sender == null) return;

            await semaphore.WaitAsync();
            try
            {
                var mediaProps = await TryGetMediaPropertiesWithThumbnailRetryAsync(sender);
                if (mediaProps == null) return;

                sessionMediaProperties = mediaProps;

                string newTitle = mediaProps.Title ?? string.Empty;
                string newAlbum = mediaProps.AlbumTitle ?? string.Empty;
                string newArtist = mediaProps.Artist ?? string.Empty;

                bool isNewSong = currentSong == null || !currentSong.CheckIfSameSimple(newTitle, newAlbum);
                if (isNewSong)
                {
                    currentSong = new SongObject();
                    ActuallyUpdateTiming();
                }

                // Materialize thumbnail before SongChanged() if present; otherwise fall back to cache
                var cover = await TryReadCoverAsync(mediaProps.Thumbnail)
                            ?? GetCachedCover(newArtist, newAlbum, newTitle);
                if (cover != null)
                {
                    CacheCover(newArtist, newAlbum, newTitle, cover);
                }

                SetLyrics(-1, string.Empty);
                await Task.WhenAll(
                    TaskAPI.IgnoreExceptionsAsync(RequestSongID()),
                    TaskAPI.IgnoreExceptionsAsync(GetLyrics())
                );

                await Task.Delay(500);
                SongChanged();
            }
            catch { }
            finally
            {
                semaphore.Release();
            }
        }
        private static readonly ConcurrentDictionary<string, byte[]> CoverCache = new();
        private const int MaxCachedCovers = 256;

        private static string BuildCoverKey(string artist, string album, string title)
        {
            string trackPart = string.IsNullOrWhiteSpace(album) ? title : string.Empty;
            return $"{artist}|{album}|{trackPart}";
        }
        private static byte[]? GetCachedCover(string artist, string album, string title) =>
            CoverCache.TryGetValue(BuildCoverKey(artist, album, title), out var bytes) ? bytes : null;

        private static void CacheCover(string artist, string album, string title, byte[] bytes)
        {
            if (bytes.Length == 0) return;

            if (CoverCache.Count >= MaxCachedCovers)
            {
                // Simple eviction to keep memory bounded; swap for MemoryCache if you need LRU/TTL
                var oldestKey = CoverCache.Keys.FirstOrDefault();
                if (oldestKey != null) CoverCache.TryRemove(oldestKey, out _);
            }

            CoverCache[BuildCoverKey(artist, album, title)] = bytes;
        }

        private static async Task<byte[]?> TryReadCoverAsync(IRandomAccessStreamReference? thumbnail)
        {
            if (thumbnail == null) return null;

            try
            {
                using IRandomAccessStreamWithContentType stream = await thumbnail.OpenReadAsync();
                if (stream == null || stream.Size == 0 || stream.Size > int.MaxValue)
                    return null;

                using var inputStream = stream.GetInputStreamAt(0);
                using var memoryStream = new MemoryStream((int)stream.Size);

                var buffer = new Windows.Storage.Streams.Buffer(64 * 1024);
                while (true)
                {
                    await inputStream.ReadAsync(buffer, buffer.Capacity, InputStreamOptions.None);
                    if (buffer.Length == 0) break;

                    byte[] chunk = buffer.ToArray();
                    memoryStream.Write(chunk, 0, chunk.Length);
                }

                return memoryStream.ToArray();
            }
            catch
            {
                return null;
            }
        }
        private static async Task<GlobalSystemMediaTransportControlsSessionMediaProperties?>
            TryGetMediaPropertiesWithThumbnailRetryAsync(GlobalSystemMediaTransportControlsSession sender)
        {
            var props = await sender.TryGetMediaPropertiesAsync();
            if (props == null) return null;

            string initialTitle = props.Title ?? string.Empty;
            string initialAlbum = props.AlbumTitle ?? string.Empty;

            // Short re-polls only while the session is still on the same track
            int[] delaysMs = { 250, 500, 1000 };
            foreach (int delay in delaysMs)
            {
                if (props.Thumbnail != null)
                    return props;

                await Task.Delay(delay);

                var refreshed = await sender.TryGetMediaPropertiesAsync();
                if (refreshed == null) break;

                if ((refreshed.Title ?? string.Empty) != initialTitle ||
                    (refreshed.AlbumTitle ?? string.Empty) != initialAlbum)
                {
                    // Track moved on; let the newer event handle it
                    return refreshed;
                }

                props = refreshed;
            }

            return props;
        }
        private static void UpdateTiming(GlobalSystemMediaTransportControlsSession sender, TimelinePropertiesChangedEventArgs args)
        {
            timelineProperties = sender.GetTimelineProperties();
            syncOffset = timelineProperties.Position.TotalMilliseconds - progressSmoother.ElapsedMilliseconds;
            songEndMs = timelineProperties.EndTime.TotalMilliseconds;
            songEnd = TimeSpan.FromMilliseconds(songEndMs);
        }
        private static void ActuallyUpdateTiming()
        {
            songElapsed = TimeSpan.FromMilliseconds(SongElapsedMs());
            double progressPercent = 0.0;
            if (timelineProperties != null && timelineProperties.EndTime.TotalMilliseconds > 0)
            {
                progressPercent = (timelineProperties.Position.TotalMilliseconds / timelineProperties.EndTime.TotalMilliseconds) * 100.0;
                progressPercent = Math.Clamp(progressPercent, 0.0, 100.0);
            }
            string elapsedStr = FormatTimeSpan(songElapsed);
            string endStr = FormatTimeSpan(songEnd);
            SetTime(elapsedStr, endStr, progressPercent);
            try
            {
                GetExactLyric();
            } catch { }
            try
            {
                DiscordAPI.PushPresenceDiscord(DiscordAPI.PresenceBuilder(songElapsed, songEnd));
            } catch { }
        }

        private static string FormatTimeSpan(TimeSpan ts)
        {
            int totalMinutes = (int)ts.TotalMinutes;
            return $"{totalMinutes}:{ts.Seconds:D2}";
        }
        private static readonly System.Timers.Timer callerTimer = new()
        {
            AutoReset = true,
            Interval = 1000,
        };
        public static void SetTime(string currentTime, string duration, double progress)
        {
            songElapsedFormatted = currentTime;
            songEndFormatted = duration;
            songProgress = progress;
            SongTimingChanged();
        }
        public static void SetLyrics(int index, string lyrics)
        {
            currentLyricIndex = index;
            currentLyric = lyrics;
            SongLyricChanged();
        }
        public static async Task RequestSongID()
        {
            try
            {
                string queryArtistName = currentSong.artist;
                string querySongName = currentSong.title;
                string queryAlbumName = currentSong.album;
                if (queryAlbumName != "")
                {
                    queryAlbumName += $"+AND+release:{HttpUtility.UrlEncode(queryAlbumName)}";
                }
                string cleanSongName = RegexHelper.StripSpecialCharsRegex().Replace(querySongName, "");
                string queryURL = $"https://musicbrainz.org/ws/2/recording/?query={HttpUtility.UrlEncode(cleanSongName)}{queryAlbumName}+AND+artist:{HttpUtility.UrlEncode(queryArtistName.Replace(" - Topic", ""))}+AND+status:official&release-group-type=album,single,ep,lp&fmt=json";

                var queryResponse = httpWrapper.GetStringAsync(queryURL);
                StringReader readerlyric0 = new(queryResponse.Result);
                JToken array = JToken.Parse(queryResponse.Result)["recordings"];
                int count = array.Count();
                int i = 0;
                double testa = TimeSpan.ParseExact(songEndFormatted, @"m\:ss", null).TotalMilliseconds;
                while (array[i]["length"] == null || Math.Abs((int)array[i]["length"] - testa) > 3000 || (array[i]["releases"][0]["artist-credit"][0]["name"].ToString() == "Various Artists"))
                {
                    i++;
                }
                currentSong.artist = array[i]["artist-credit"][0]["name"].ToString();
                currentSong.SetReleaseDate(array[i]["first-release-date"].ToString());
                currentSong.album = array[i]["releases"][0]["title"].ToString();
                currentSong.SetAlbumCover("https://coverartarchive.org/release/" + array[i]["releases"][0]["id"] + "/front");
            }
            catch { }
        }
        public static async Task GetLyrics()
        {
            try
            {
                if (currentSong.title != "")
                {
                    string url2 = $"https://lrclib.net/api/search?q={HttpUtility.UrlEncode($"{currentSong.title} {currentSong.artist.Replace(" - Topic", "")} {currentSong.album}")}";
                    var response2 = httpWrapper.GetStringAsync(url2);
                    StringReader readerlyric0 = new(response2.Result);
                    JToken array = JArray.Parse(response2.Result);
                    int count = array.Count();
                    int i = 0;
                    double testa = TimeSpan.ParseExact(songEndFormatted, @"m\:ss", null).TotalMilliseconds;
                    while (JArray.Parse(response2.Result)[i]["syncedLyrics"].ToString() == "" || Math.Abs(double.Parse(array[i]["duration"].ToString()) * 1000 - testa) > 3000)
                    {
                        int ia = Math.Abs(int.Parse(TimeSpan.ParseExact(songEndFormatted, @"m\:ss", null).TotalMilliseconds.ToString()) - (int)(double.Parse(JArray.Parse(response2.Result)[i]["duration"].ToString()) * 1000));
                        if (JArray.Parse(response2.Result)[i]["syncedLyrics"].ToString() == "" && Math.Abs(double.Parse(array[i]["duration"].ToString()) * 1000 - testa) <= 3000)
                        {
                            currentSong.nonTimedLyrics = JArray.Parse(response2.Result)[i]["plainLyrics"].ToString();
                        }
                        i++;
                    }
                    int isd = Math.Abs(int.Parse(TimeSpan.ParseExact(songEndFormatted, @"m\:ss", null).TotalMilliseconds.ToString()) - (int)(double.Parse(JArray.Parse(response2.Result)[i]["duration"].ToString()) * 1000));
                    string lyrics = JArray.Parse(response2.Result)[i]["syncedLyrics"].ToString();
                    List<double> timestamps = [];
                    List<string> lyricsList = [];
                    foreach (string line in lyrics.Split("\n"))
                    {
                        Match match = RegexHelper.TimestampRegex().Match(line);

                        if (match.Success)
                        {
                            double time = TimeSpan.ParseExact(match.Groups[1].Value.Trim(), @"mm\:ss\.ff", CultureInfo.InvariantCulture).TotalMilliseconds;
                            timestamps.Add(time);
                            string Lyric = match.Groups[2].Value.Trim();
                            if (Lyric == "")
                            {
                                Lyric = "♪‎‎ ";
                            }
                            lyricsList.Add(Lyric);
                        }
                    }
                    currentSong.timedLyricsTimestamps = [.. timestamps];
                    currentSong.timedLyricsText = [.. lyricsList];
                }
                else
                {
                    throw new Exception();
                }
                currentSong.SetLyricsType();
            }
            catch
            {
                currentLyricIndex = 0;
            }
        }
        private static void GetExactLyric()
        {
            try
            {
                int i = 0;
                double songElapsed = SongElapsedMs();
                while (songElapsed > currentSong.timedLyricsTimestamps[i])
                {
                    i++;
                }
                currentLyric = currentSong.timedLyricsText[i - 1];
                currentLyricIndex = i - 1;
                SongLyricChanged();
            }
            catch { }
        }
        public static string BuildDetails()
        {
            string details = currentSong.artist; 
            if(currentSong.hasReleaseDate)
            {
                details += " · " + currentSong.releaseDate;
            }
            return details;
        }
        private static void CheckStatus(GlobalSystemMediaTransportControlsSession sender, PlaybackInfoChangedEventArgs args)
        {
            playbackInfo = currentSession.GetPlaybackInfo();
        }
        public static void SongChanged()
        {
            CallInfoUpdate?.Invoke();
        }
        public static void SongTimingChanged()
        {
            CallTimingUpdate?.Invoke();
        }
        public static void SongLyricChanged()
        {
            CallLyricUpdate?.Invoke();
        }
        public static void SongCoverChanged()
        {
            CallCoverUpdate?.Invoke();
        }
    }
}
