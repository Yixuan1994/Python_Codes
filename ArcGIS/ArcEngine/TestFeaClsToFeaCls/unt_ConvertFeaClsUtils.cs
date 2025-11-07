using ESRI.ArcGIS.esriSystem;
using ESRI.ArcGIS.Geodatabase;
using ESRI.ArcGIS.Geometry;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestFeaClsToFeaCls
{
    public class ConvertFeaClsUtils
    {
        public static IFeatureClass ConvertFeatureClass(IFeatureClass SourceFeatureClass,
                                                       IWorkspace TargetWorkspace,
                                                       IFeatureDataset TargetFeatureDataset,
                                                       string TargetFeatureClassName,
                                                       IQueryFilter QueryFilter,
                                                       IFields Fields)
        {
            if (SourceFeatureClass == null)
            {
                return null;
            }

            IFeatureClass pFeaCls = ZtGeo.AeUtils.WorkspaceUtils.GetFeatureClass(TargetWorkspace, TargetFeatureClassName);
            if (pFeaCls != null)
            {
                IName pToFDName, pToWksName, pFrmName;
                try
                {
                    pFrmName = (SourceFeatureClass as IDataset).FullName;
                    IFeatureClassName pFrmFeaClsName = pFrmName as IFeatureClassName;

                    IFeatureDataConverter pFDConvert = new FeatureDataConverterClass();
                    IFeatureClassName pToFeaClsName = (pFeaCls as IDataset).FullName as IFeatureClassName;
                    pFDConvert.ConvertFeatureClass(pFrmFeaClsName, QueryFilter, null, pToFeaClsName, null, null, string.Empty, 1000, 0);
                    return pFeaCls;
                }
                catch (Exception e)
                {
                    CommonFun.WriteException(e, ConstDef.CONVERT_LOG);
                    return null;
                }
                
            }
            else
            {
                IName pToFDName, pToWksName, pFrmName;
                IFeatureDatasetName pFDCName = null;
                IDatasetName pToFeaDsName = null;
                IEnumFieldError pErrField;

                try
                {
                    if (Fields != null)
                    {
                        IClone pClone = Fields as IClone;
                        Fields = pClone.Clone() as IFields;
                    }

                    if (TargetFeatureDataset != null)
                    {
                        pToFDName = TargetFeatureDataset.FullName;
                        pFDCName = pToFDName as IFeatureDatasetName;
                        pToFeaDsName = pToFDName as IDatasetName;
                    }

                    pToWksName = (TargetWorkspace as IDataset).FullName;
                    IWorkspaceName pWksName = pToWksName as IWorkspaceName;
                    ////创建要导入的图层
                    IDatasetName pToDsName = new FeatureClassNameClass();
                    pToDsName.Name = TargetFeatureClassName;
                    pToDsName.WorkspaceName = pWksName;
                    IFeatureClassName pToFeaClsName = pToDsName as IFeatureClassName;
                    ////获取目标图层属性
                    pFrmName = (SourceFeatureClass as IDataset).FullName;
                    IFeatureClassName pFrmFeaClsName = pFrmName as IFeatureClassName;
                    IFields pFrmFields = SourceFeatureClass.Fields;
                    if (Fields == null)
                    {
                        IClone pClone1 = pFrmFields as IClone;
                        pFrmFields = pClone1.Clone() as IFields;
                        IFieldChecker pFieldChecker = new FieldCheckerClass();
                        pFieldChecker.Validate(pFrmFields, out pErrField, out Fields);
                    }
                    ////
                    IField pGeoFld;
                    IGeometryDef pGeoDef = null;
                    for (int j = 0; j < Fields.FieldCount; j++)
                    {
                        pGeoFld = Fields.get_Field(j);
                        if (pGeoFld.Type == esriFieldType.esriFieldTypeGeometry)
                        {
                            pGeoDef = pGeoFld.GeometryDef;
                            break;
                        }
                    }

                    ISpatialReference pSR = null;
                    if (pGeoDef != null)
                    {
                        pSR = pGeoDef.SpatialReference;
                    }

                    IFeatureDataConverter pFDConvert = new FeatureDataConverterClass();
                    pFDConvert.ConvertFeatureClass(pFrmFeaClsName, QueryFilter, pFDCName, pToFeaClsName, pGeoDef, Fields, string.Empty, 1000, 0);
                    return ZtGeo.AeUtils.WorkspaceUtils.GetFeatureClass(TargetWorkspace, TargetFeatureClassName);
                }
                catch (Exception e)
                {
                    CommonFun.WriteException(e, ConstDef.CONVERT_LOG);
                    return null;
                }
            }
        }

    }
}
