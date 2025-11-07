using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestFeaClsToFeaCls
{
    public class CommonFun
    {
        public static void WriteLog(string sMsg, string sLogName)
        {
            Console.WriteLine(sMsg);
            ZtGeo.CommonUtils.LogWriter.WriteLog(sLogName, sMsg);
        }

        public static void WriteException(Exception e, string sLogName)
        {
            Console.WriteLine(e.Message);
            ZtGeo.CommonUtils.LogWriter.WriteLog(sLogName, e);
        }
    }
}
