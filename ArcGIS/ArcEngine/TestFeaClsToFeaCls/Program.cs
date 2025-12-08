using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using ESRI.ArcGIS.esriSystem;
using ESRI.ArcGIS.Geodatabase;
using ESRI.ArcGIS.Geoprocessing;

namespace TestFeaClsToFeaCls
{
    static class Program
    {
        /// <summary>
        /// 应用程序的主入口点。
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            try
            {
                ESRI.ArcGIS.RuntimeManager.Bind(ESRI.ArcGIS.ProductCode.Desktop);


                if (!ZtGeo.AeUtils.LicenseUtils.InitializeArcObjectsLicense())
                {
                    MessageBox.Show("无效的ArcGis Licnese 服务！");
                    System.Windows.Forms.Application.Exit();
                }

                Console.WriteLine("获取工作空间......");
                //IWorkspace pWks = ZtGeo.AeUtils.WorkspaceUtils.OpenSdeWorkspace("172.18.2.50",
                //                                                                "sde:oracle11g:172.18.2.50/orcl",
                //                                                                "BDCDJ",
                //                                                                "Jszrzy_2023001",
                //                                                                "SDE.DEFAULT");
                //IWorkspace pWks = ZtGeo.AeUtils.WorkspaceUtils.OpenSdeWorkspace("localhost",
                //                                                                "sde:oracle11g:localhost/orcl",
                //                                                                "BDC_DJGL",
                //                                                                "BDC_DJGL",
                //                                                                "SDE.DEFAULT");

                //IWorkspace pWks = ZtGeo.AeUtils.WorkspaceUtils.OpenSdeWorkspace("172.18.101.88",
                //                                                                "sde:oracle11g:172.18.101.88/orcl",
                //                                                                "TEST_BDCDJ",
                //                                                                "TEST_BDCDJApr_2006",
                //                                                                "SDE.DEFAULT");


                IWorkspace pWks = ZtGeo.AeUtils.WorkspaceUtils.CreateLocalWorkspace(@"H:\WorkFiles\ZTGEO\江苏地籍数据库建设项目\测试汇交包数据\DjhjPrj\DjhjProject\DjhjProject.gdb");

                IFeatureClass pFeaCls = ZtGeo.AeUtils.WorkspaceUtils.GetFeatureClass(pWks, "JTTDSYQ_2024_BF");
                //IWorkspace pOutputWks = ZtGeo.AeUtils.WorkspaceUtils.CreateLocalWorkspace(@"H:\WorkFiles\ZTGEO\江苏地籍数据库建设项目\测试汇交包数据\DjhjPrj\DjhjProject\CopyFeaClsTest.gdb");
                //IFeatureClass pFeaCls = ZtGeo.AeUtils.WorkspaceUtils.GetShpFeatureClass(@"H:\WorkFiles\ZTGEO\江苏地籍数据库建设项目\测试汇交包数据\DjhjPrj\DjhjProject\JTTDSYQ_2024_BF.shp");
                IWorkspace pOutputWks = ZtGeo.AeUtils.WorkspaceUtils.OpenSdeWorkspace("172.18.101.88",
                                                                                "sde:oracle11g:172.18.101.88/orcl",
                                                                                "TEST_BDCDJ2",
                                                                                "TEST_BDCDJ2Apr_2006",
                                                                                "SDE.DEFAULT");
                //ConvertFeaCls(pFeaCls, pOutputWks, "ZD_JSYDSYQ_DB_Convert");
                ExcuteGP(pFeaCls, pOutputWks, "JTTDSYQ_2024_BF");
                //ExcuteGP2(pFeaCls, pOutputWks, "JTTDSYQ_2024_BF");
                //ExcuteLoad(pFeaCls, pOutputWks, "JTTDSYQ_2024_BF");
            }
            catch (Exception e)
            { }
        }

        /// <summary>
        /// 调用ConvertFeatureClass
        /// </summary>
        /// <param name="pSrcFeaCls"></param>
        /// <param name="pOutputWks"></param>
        /// <param name="outputFeaClsName"></param>
        private static void ConvertFeaCls(IFeatureClass pSrcFeaCls, IWorkspace pOutputWks, string outputFeaClsName)
        {
            try
            {
                string sMsg = "--------------------------------------------开始执行--------------------------------------------";
                DateTime startTime = DateTime.Now;
                CommonFun.WriteLog(sMsg, ConstDef.CONVERT_LOG);
                IFeatureClass pOutputFeaCls = ConvertFeaClsUtils.ConvertFeatureClass(pSrcFeaCls,
                                                                                           pOutputWks,
                                                                                           null,
                                                                                           outputFeaClsName,
                                                                                           new QueryFilter()
                                                                                           {
                                                                                               WhereClause = "1=1"
                                                                                           },
                                                                                           pSrcFeaCls.Fields);
                if (pOutputFeaCls != null)
                {
                    sMsg = "执行成功";
                }
                else
                {
                    sMsg = "执行失败";
                }

                DateTime endTime = DateTime.Now;
                CommonFun.WriteLog(sMsg, ConstDef.CONVERT_LOG);
                TimeSpan timeSpan = endTime - startTime;
                sMsg = $"耗时：{timeSpan.Hours}:{timeSpan.Minutes}:{timeSpan.Seconds}";
                CommonFun.WriteLog(sMsg, ConstDef.CONVERT_LOG);
                sMsg = "--------------------------------------------执行结束--------------------------------------------";
                CommonFun.WriteLog(sMsg, ConstDef.CONVERT_LOG);
            }
            catch (Exception e)
            {
                CommonFun.WriteException(e, ConstDef.CONVERT_LOG);
            }
        }

        /// <summary>
        /// 执行GP
        /// </summary>
        /// <param name="pSrcFeaCls"></param>
        /// <param name="pOutputWks"></param>
        /// <param name="outputFeaClsName"></param>
        private static void ExcuteGP(IFeatureClass pSrcFeaCls, IWorkspace pOutputWks, string outputFeaClsName)
        {
            try
            {
                IFeatureClass pTarFeaCls = ZtGeo.AeUtils.WorkspaceUtils.GetFeatureClass(pOutputWks, outputFeaClsName);
                string sMsg = "--------------------------------------------开始执行--------------------------------------------";
                CommonFun.WriteLog(sMsg, ConstDef.APPEND_LOG);
                int iSrcCount = pSrcFeaCls.FeatureCount(null);
                CommonFun.WriteLog($"一共要导入{iSrcCount}条数据", ConstDef.APPEND_LOG);

                DateTime startTime = DateTime.Now;
                CommonFun.WriteLog($"开始时间：{startTime}", ConstDef.APPEND_LOG);
                CommonFun.WriteLog("新开进程执行Append调用逻辑：", ConstDef.APPEND_LOG);
                //bool bIsSuccess = GpRunner.ExcuteFeaClsToFeaCls(pSrcFeaCls, sWksPath, outputFeaClsName, "1=1");

                bool bIsSuccess = GpRunner.ExcuteAppend(pSrcFeaCls, pTarFeaCls, null);
                if (bIsSuccess)
                {
                    sMsg = "执行成功";
                }
                else
                {
                    sMsg = "执行失败";
                }

                DateTime endTime = DateTime.Now;
                CommonFun.WriteLog(sMsg, ConstDef.APPEND_LOG);
                TimeSpan timeSpan = endTime - startTime;
                sMsg = $"耗时：{timeSpan.Hours}:{timeSpan.Minutes}:{timeSpan.Seconds}";
                CommonFun.WriteLog(sMsg, ConstDef.APPEND_LOG);
                sMsg = "--------------------------------------------执行结束--------------------------------------------";
                CommonFun.WriteLog(sMsg, ConstDef.APPEND_LOG);
            }
            catch (Exception e)
            {
                CommonFun.WriteException(e, ConstDef.APPEND_LOG);
            }
        }

        private static void ExcuteGP2(IFeatureClass pSrcFeaCls, IWorkspace pOutputWks, string outputFeaClsName)
        {
            try
            {
                string sMsg = "--------------------------------------------开始执行--------------------------------------------";
                CommonFun.WriteLog(sMsg, ConstDef.APPEND_LOG);
                int iSrcCount = pSrcFeaCls.FeatureCount(null);
                CommonFun.WriteLog($"一共要导入{iSrcCount}条数据", ConstDef.APPEND_LOG);

                DateTime startTime = DateTime.Now;
                CommonFun.WriteLog($"开始时间：{startTime}", ConstDef.APPEND_LOG);
                CommonFun.WriteLog("汇交工具的Append调用逻辑：", ConstDef.APPEND_LOG);
                string sWksPath = pOutputWks.Type == esriWorkspaceType.esriRemoteDatabaseWorkspace ?
                    ZtGeo.AeUtils.WorkspaceUtils.GetCatalogPath(pOutputWks) : pOutputWks.PathName;
                string sWksPathInput = (pSrcFeaCls as IDataset).Workspace.Type == esriWorkspaceType.esriRemoteDatabaseWorkspace ?
                    ZtGeo.AeUtils.WorkspaceUtils.GetCatalogPath((pSrcFeaCls as IDataset).Workspace) : (pSrcFeaCls as IDataset).Workspace.PathName;
                bool bIsSuccess = GpRunner.ExcuteAppend2(System.IO.Path.Combine(sWksPathInput, (pSrcFeaCls as IDataset).Name), System.IO.Path.Combine(sWksPath, outputFeaClsName), null);
                if (bIsSuccess)
                {
                    sMsg = "执行成功";
                }
                else
                {
                    sMsg = "执行失败";
                }

                DateTime endTime = DateTime.Now;
                CommonFun.WriteLog(sMsg, ConstDef.APPEND_LOG);
                TimeSpan timeSpan = endTime - startTime;
                sMsg = $"耗时：{timeSpan.Hours}:{timeSpan.Minutes}:{timeSpan.Seconds}";
                CommonFun.WriteLog(sMsg, ConstDef.APPEND_LOG);
                sMsg = "--------------------------------------------执行结束--------------------------------------------";
                CommonFun.WriteLog(sMsg, ConstDef.APPEND_LOG);
            }
            catch (Exception e)
            {
                CommonFun.WriteException(e, ConstDef.APPEND_LOG);
            }
            
        }

        private static void ExcuteLoad(IFeatureClass pSrcFeaCls, IWorkspace pOutputWks, string outputFeaClsName)
        {
            try
            {
                IFeatureClass pTarFeaCls = ZtGeo.AeUtils.WorkspaceUtils.GetFeatureClass(pOutputWks, outputFeaClsName);
                string sMsg = "--------------------------------------------开始执行--------------------------------------------";
                CommonFun.WriteLog(sMsg, ConstDef.LOAD_LOG);
                int iSrcCount = pSrcFeaCls.FeatureCount(null);
                CommonFun.WriteLog($"一共要导入{iSrcCount}条数据", ConstDef.LOAD_LOG);

                DateTime startTime = DateTime.Now;
                CommonFun.WriteLog($"开始时间：{startTime}", ConstDef.LOAD_LOG);
                //string sWksPath = pOutputWks.Type == esriWorkspaceType.esriRemoteDatabaseWorkspace ?
                //    ZtGeo.AeUtils.WorkspaceUtils.GetCatalogPath(pOutputWks) : pOutputWks.PathName;
                //bool bIsSuccess = GpRunner.ExcuteFeaClsToFeaCls(pSrcFeaCls, sWksPath, outputFeaClsName, "1=1");

                bool bIsSuccess = LoadFeaturesUtils.LoadFeatures(pSrcFeaCls, "1=1", pTarFeaCls);
                if (bIsSuccess)
                {
                    sMsg = "执行成功";
                }
                else
                {
                    sMsg = "执行失败";
                }

                DateTime endTime = DateTime.Now;
                CommonFun.WriteLog(sMsg, ConstDef.LOAD_LOG);
                TimeSpan timeSpan = endTime - startTime;
                sMsg = $"耗时：{timeSpan.Hours}:{timeSpan.Minutes}:{timeSpan.Seconds}";
                CommonFun.WriteLog(sMsg, ConstDef.LOAD_LOG);
                sMsg = "--------------------------------------------执行结束--------------------------------------------";
                CommonFun.WriteLog(sMsg, ConstDef.LOAD_LOG);
            }
            catch (Exception e)
            {
                CommonFun.WriteException(e, ConstDef.LOAD_LOG);
            }
        }
    }
}
