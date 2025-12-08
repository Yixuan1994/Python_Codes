using ESRI.ArcGIS.DataManagementTools;
using ESRI.ArcGIS.Geodatabase;
using ESRI.ArcGIS.Geoprocessing;
using ESRI.ArcGIS.Geoprocessor;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestFeaClsToFeaCls
{
    public class GpRunner
    {
        public static bool ExcuteFeaClsToFeaCls(IFeatureClass sInFea, string outputLocation, string sOutName, string sFilter)
        {
            bool bIsOK = true;
            try
            {
                ESRI.ArcGIS.ConversionTools.FeatureClassToFeatureClass pTool = new ESRI.ArcGIS.ConversionTools.FeatureClassToFeatureClass();
                pTool.in_features = sInFea;
                pTool.out_path = outputLocation;
                pTool.out_name = sOutName;
                pTool.where_clause = sFilter;
                ZtGeo.AoUtils.GeoProcessor pGeoPro = new ZtGeo.AoUtils.GeoProcessor();
                pGeoPro.CreateNewGPThread = false;
                if (!pGeoPro.FeatureClassToFeatureClass(pTool))
                {
                    bIsOK = false;
                    ZtGeo.CommonUtils.LogWriter.WriteLog(ConstDef.FEACLS_TO_FEACLS_LOG, pGeoPro.GetResultMessage());
                }
            }
            catch (Exception ex)
            {
                bIsOK = false;
                ZtGeo.CommonUtils.LogWriter.WriteLog(ConstDef.FEACLS_TO_FEACLS_LOG, ex.Message);
            }
            return bIsOK;
        }

        /// <summary>
        /// 新开进程执行Append GP,106万连测试服务器执行效率和Pro的Append基本持平
        /// </summary>
        /// <param name="pInputFeaCls"></param>
        /// <param name="pTarFeaCls"></param>
        /// <param name="pFieldMapping"></param>
        /// <returns></returns>
        public static bool ExcuteAppend(IFeatureClass pInputFeaCls, IFeatureClass pTarFeaCls, IGPFieldMapping pFieldMapping)
        {
            bool bIsOK = true;
            try
            {
                ESRI.ArcGIS.DataManagementTools.Append pTool = new ESRI.ArcGIS.DataManagementTools.Append();
                pTool.inputs = pInputFeaCls;
                pTool.target = pTarFeaCls;
                pTool.schema_type = "NO_TEST";
                if (pFieldMapping != null)
                {
                    pTool.field_mapping = pFieldMapping;
                }


                ZtGeo.AoUtils.GeoProcessor pGeoPro = new ZtGeo.AoUtils.GeoProcessor();
                pGeoPro.CreateNewGPThread = false;
                if (!pGeoPro.Append(pTool))
                {
                    bIsOK = false;
                    CommonFun.WriteLog(pGeoPro.GetResultMessage(), ConstDef.APPEND_LOG);
                }
            }
            catch (Exception ex)
            {
                bIsOK = false;
                CommonFun.WriteException(ex, ConstDef.APPEND_LOG);
            }
            return bIsOK;
        }

        public static bool ExcuteAppend2(string sInputFullPath, string sOutputFullPath, IGPFieldMapping pFieldMapping)
        {
            Append appendTool = new Append
            {
                inputs = sInputFullPath,
                target = sOutputFullPath,
                schema_type = "NO_TEST"
            };

            if (pFieldMapping != null)
            {
                appendTool.field_mapping = pFieldMapping;
            }

            Geoprocessor GP = new Geoprocessor()
            {
                OverwriteOutput = true
            };

            try
            {
                GP.Execute(appendTool, null);
            }
            catch (Exception)
            {
                string msg = string.Empty;
                for (int i = 0; i < GP.MessageCount; i++)
                {
                    msg += GP.GetMessage(i) + Environment.NewLine;
                }

                CommonFun.WriteLog(msg, ConstDef.APPEND_LOG);
                return false;
            }

            return true;
        }
    }
}
