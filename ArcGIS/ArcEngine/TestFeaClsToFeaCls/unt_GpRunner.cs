using ESRI.ArcGIS.Geodatabase;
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
    }
}
