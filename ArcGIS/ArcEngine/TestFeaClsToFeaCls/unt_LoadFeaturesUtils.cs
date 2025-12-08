using ESRI.ArcGIS.EditorExt;
using ESRI.ArcGIS.Geodatabase;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestFeaClsToFeaCls
{
    public class LoadFeaturesUtils
    {
        public static bool LoadFeatures(IFeatureClass pSrcFeaCls, string sWhereClause, IFeatureClass pTarFeaCls)
        {
            bool bIsSuccess = false;
            if (pSrcFeaCls == null)
            {
                return bIsSuccess;
            }

            IObjectLoader pObjLoader = null;
            IEnumInvalidObject invalidObject = null;
            IQueryFilter queryFilter = null;
            try
            {
                queryFilter = new QueryFilterClass();
                queryFilter.WhereClause = sWhereClause;
                IFields pFlds = new Fields();
                IFieldsEdit fieldsEdit = pFlds as IFieldsEdit;

                List<string> subFlds = new List<string>();
                for (int i = 0; i < pTarFeaCls.Fields.FieldCount; i++)
                {
                    IField pTarFld = pTarFeaCls.Fields.get_Field(i);
                    int srcFldIndex = pSrcFeaCls.Fields.FindField(pTarFld.Name);
                    if (srcFldIndex > -1)
                    {
                        subFlds.Add(pSrcFeaCls.Fields.get_Field(srcFldIndex).Name);
                        fieldsEdit.AddField(pTarFld);
                    }
                }

                queryFilter.SubFields = string.Join(",", subFlds);
                pObjLoader = new ObjectLoader();
                pObjLoader.LoadObjects(null, pSrcFeaCls as ITable, queryFilter, pTarFeaCls as ITable, fieldsEdit, false, 0, false, false, 20, out invalidObject);
                if (invalidObject != null)
                {
                    IInvalidObjectInfo invalidObjectInfo = invalidObject.Next();
                    if (invalidObjectInfo != null)
                    {
                        CommonFun.WriteException(new Exception(invalidObject.ToString()), ConstDef.LOAD_LOG);
                    }
                }
                else
                {
                    bIsSuccess = true;
                }
            }
            catch (Exception e)
            {
                CommonFun.WriteException(e, ConstDef.LOAD_LOG);
            }
            finally
            {
                ESRI.ArcGIS.ADF.ComReleaser.ReleaseCOMObject(pObjLoader);
                ESRI.ArcGIS.ADF.ComReleaser.ReleaseCOMObject(invalidObject);
                ESRI.ArcGIS.ADF.ComReleaser.ReleaseCOMObject(queryFilter);
            }

            return bIsSuccess;
        }
    }
}
