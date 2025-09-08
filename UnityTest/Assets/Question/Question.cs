using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Random = UnityEngine.Random;

/**
**U3D开发工程师校招笔试题**

按照要求在 {@link Question.onStartBtnClick} 中编写一段异步任务处理逻辑，具体执行步骤如下：
1. 调用 {@link Question.loadConfig} 加载配置文件，获取资源列表
2. 根据资源列表调用 {@link Question.loadFile} 加载资源文件
3. 资源列表中的所有文件加载完毕后，调用 {@link Question.initSystem} 进行系统初始化
4. 系统初始化完成后，打印日志

附加要求
1. 加载文件时，需要做并发控制，最多并发 3 个文件
2. 加载文件时，需要添加超时控制，超时时间为 3 秒
3. 加载文件失败时，需要对单文件做 backoff retry 处理，重试次数为 3 次
4. 对错误进行捕获并打印输出
*/

public class Question : MonoBehaviour
{
    // 用于记录失败的文件和对应的异常
    private Dictionary<string, Exception> failedFiles = new Dictionary<string, Exception>();

    // 定义重要文件列表（根据实际需求调整）
    private HashSet<string> criticalFiles = new HashSet<string>
    {
        "file-10",
        "file-11",
        "file-25",
    };

    public async void OnStartBtnClick()
    {
        failedFiles.Clear();
        try
        {
            string[] files = await LoadConfig();
            List<Task> tasks = new List<Task>();
            SemaphoreSlim semaphoreslim = new SemaphoreSlim(3); // 并发控制，最多3个文件
            foreach (string file in files)
            {
                // 加载文件，超时3秒，重试3次
                tasks.Add(LoadFileWithRetryAndTimeout(file, semaphoreslim, 3, 3000));
            }
            await Task.WhenAll(tasks);

            // 判断加载失败的文件中是否有重要文件
            if (failedFiles.Count > 0)
            {
                bool criticalFileFailed = false;
                foreach (var failedFile in failedFiles.Keys)
                {
                    if (criticalFiles.Contains(failedFile))
                    {
                        criticalFileFailed = true;
                        Debug.LogError($"关键文件 {failedFile} 加载失败: {failedFiles[failedFile].Message}");
                    }
                }

                // 如果有关键文件失败，则中止初始化
                if (criticalFileFailed)
                {
                    throw new Exception("Critical File Failed！");
                }
                else
                {
                    Debug.LogWarning("Non-critical File Failed！Continue to InitSystem.");
                }
            }
            // 资源列表中的所有文件加载完毕后，重要文件加载成功
            await InitSystem();
            Debug.Log("System initialized successfully.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Initialization Error: {ex.Message}");
            if (ex is AggregateException aggEx)
            {
                foreach (var innerEx in aggEx.Flatten().InnerExceptions)
                {
                    Debug.LogError($"Initialization Exception: {innerEx.Message}");
                }
            }
        }
    }

    private async Task LoadFileWithRetryAndTimeout(string file, SemaphoreSlim semaphoreslim, int maxRetryCount, int timeoutMilliseconds)
    {
        int retryCount = 0;
        Exception lastException = null;
        while (retryCount < maxRetryCount)
        {
            await semaphoreslim.WaitAsync();
            try
            {
                var timeoutTask = Task.Delay(timeoutMilliseconds);
                var loadTask = LoadFile(file);
                var completedTask = await Task.WhenAny(loadTask, timeoutTask);
                if (completedTask == loadTask)
                {
                    await loadTask;
                    return;
                }
                else
                {
                    throw new TimeoutException($"Loading file {file} timed out after {timeoutMilliseconds} ms.");
                }
            }
            catch (Exception ex)
            {
                retryCount++;
                Debug.LogWarning($"Attempt {retryCount} to load file {file} failed: {ex.Message}");
                if (retryCount <= maxRetryCount)
                {
                    int backoffDelay = Math.Min(1000 * (int)Math.Pow(2, retryCount - 1), 1000);
                    await Task.Delay(backoffDelay);
                }
            }
            finally
            {
                semaphoreslim.Release();
            }
        }
        //throw new Exception($"Failed to load file {file} after {maxRetryCount} attempts.");
        failedFiles[file] = lastException;
        Debug.LogError($"Failed to load file {file} after {maxRetryCount} attempts.");
    }

    public async Task<string[]> LoadConfig()
    {
        Debug.Log("load config start");
        await Task.Delay(1000);
        if (Random.value > 0.01f)
        {
            Debug.Log("load config success");
            string[] files = new string[100];
            for (int i = 0; i < 100; i++)
            {
                files[i] = $"file-{i}";
            }
            return files;
        }
        else
        {
            Debug.Log("load config failed");
            throw new System.Exception("Load config failed");
        }
    }

    public async Task LoadFile(string file)
    {
        Debug.Log($"load file start: {file}");
        await Task.Delay(Random.Range(1000, 5000));
        if (Random.value > 0.01f)
        {
            Debug.Log($"load file success: {file}");
        }
        else
        {
            Debug.Log($"load file failed: {file}");
            throw new System.Exception($"Load file failed: {file}");
        }
    }

    public async Task InitSystem()
    {
        Debug.Log("init system start");
        await Task.Delay(1000);
        Debug.Log("init system success");
    }
}
