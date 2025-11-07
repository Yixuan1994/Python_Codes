using ESRI.ArcGIS.esriSystem;
using ESRI.ArcGIS.Geoprocessing;
using System;
using System.IO;

public class GPBatchDelete
{
    public string ExecuteBatchDelete(string sdeConnection, string featureClassName,
                                   string countyCode, int batchSize)
    {
        try
        {
            // 创建Geoprocessor对象
            IGeoProcessor2 gp = new GeoProcessorClass();
            gp.OverwriteOutput = true;

            // 设置工作空间（可选）
            // gp.SetEnvironmentValue("workspace", sdeConnection);

            // 构建GP工具路径
            string toolPath = @"路径\to\DeleteFeaturesByBatch.pyt\DeleteFeaturesByBatch";

            // 准备参数数组
            IVariantArray parameters = new VarArrayClass();
            parameters.Add(sdeConnection);           // 参数0: SDE连接文件
            parameters.Add(featureClassName);        // 参数1: 要素类名称
            parameters.Add(countyCode);              // 参数2: 区县代码
            parameters.Add(batchSize);               // 参数3: 批次大小

            // 执行GP工具
            IGeoProcessorResult result = gp.Execute(toolPath, parameters, null) as IGeoProcessorResult;

            // 等待执行完成
            while (result.Status == esriJobStatus.esriJobExecuting)
            {
                System.Threading.Thread.Sleep(1000);
            }

            // 检查执行结果
            if (result.Status == esriJobStatus.esriJobSucceeded)
            {
                // 获取输出消息
                string outputMessage = result.GetOutput(4).ToString();
                return outputMessage;
            }
            else
            {
                // 获取错误信息
                string errorMessage = "GP工具执行失败: ";
                for (int i = 0; i < gp.MessageCount; i++)
                {
                    errorMessage += gp.GetMessage(i) + " ";
                }
                throw new Exception(errorMessage);
            }
        }
        catch (Exception ex)
        {
            throw new Exception("调用GP工具失败: " + ex.Message, ex);
        }
    }
}