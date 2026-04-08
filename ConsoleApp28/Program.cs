using System;
using System.IO;
using System.Threading;
using YoutubeExplode;
using YoutubeExplode.Videos.Streams;

namespace task4
{
    class Program
    {
        static Semaphore semaphore = new Semaphore(3, 3);

        static void Main(string[] args)
        {
            while (true)
            {
                Console.Write("Add youtube link to download: ");
                string? link = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(link))
                {
                    Console.WriteLine("Link bos ola bilmez.");
                    continue;
                }

                ThreadPool.QueueUserWorkItem(YouTubeDownload, link);
            }
        }

        private static void YouTubeDownload(object? state)
        {
            string? url = state as string;

            if (string.IsNullOrWhiteSpace(url))
            {
                Console.WriteLine("URL tapilmadi.");
                return;
            }

            var youtube = new YoutubeClient();

            try
            {
                if (semaphore.WaitOne(500))
                {
                    try
                    {
                        var video = youtube.Videos.GetAsync(url).GetAwaiter().GetResult();
                        var streamManifest = youtube.Videos.Streams.GetManifestAsync(video.Id).GetAwaiter().GetResult();
                        var streamInfo = streamManifest.GetMuxedStreams().GetWithHighestVideoQuality();

                        if (streamInfo == null)
                        {
                            Console.WriteLine("Stream tapilmadi.");
                            return;
                        }

                        Console.WriteLine($"[Thread {Thread.CurrentThread.ManagedThreadId}] Yuklenir: {video.Title}");

                        var fileName = string.Join("_", video.Title.Split(Path.GetInvalidFileNameChars())) + ".mp4";

                        youtube.Videos.Streams.DownloadAsync(streamInfo, fileName).GetAwaiter().GetResult();

                        Console.WriteLine($"[Thread {Thread.CurrentThread.ManagedThreadId}] Yuklenme bitdi: {video.Title}");
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                }
                else
                {
                    Console.WriteLine($"{Thread.CurrentThread.ManagedThreadId} gozleyir...");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Xeta: " + ex.Message);
            }
        }
    }
}