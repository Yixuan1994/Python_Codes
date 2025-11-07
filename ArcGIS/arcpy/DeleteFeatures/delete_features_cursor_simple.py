# -*- coding: utf-8 -*-
import arcpy
import sys

arcpy.env.overwriteOutput = True

input_fc = arcpy.GetParameterAsText(0)
where_sql = arcpy.GetParameterAsText(1)

try:
    if not input_fc:
        arcpy.AddError("No input")
        sys.exit(1)
    
    if not arcpy.Exists(input_fc):
        arcpy.AddError("Input does not exist")
        sys.exit(1)
    
    arcpy.AddMessage("Processing...")
    
    if not where_sql:
        arcpy.AddError("WHERE clause required")
        sys.exit(1)
    
    # Count features first
    temp_lyr = "cnt_lyr"
    arcpy.MakeFeatureLayer_management(input_fc, temp_lyr, where_sql)
    result = arcpy.GetCount_management(temp_lyr)
    total = int(result[0])
    arcpy.Delete_management(temp_lyr)
    
    if total == 0:
        arcpy.AddMessage("No features found")
        sys.exit(0)
    
    arcpy.AddMessage("Found: " + str(total))
    
    # Delete using DeleteFeatures_management - much faster
    arcpy.AddMessage("Using batch delete method...")
    temp_delete_lyr = "delete_lyr"
    arcpy.MakeFeatureLayer_management(input_fc, temp_delete_lyr, where_sql)
    arcpy.DeleteFeatures_management(temp_delete_lyr)
    arcpy.Delete_management(temp_delete_lyr)
    deleted = total
    
    arcpy.AddMessage("Total deleted: " + str(deleted))
    
    try:
        arcpy.SetParameter(2, deleted)
    except:
        pass
    
    arcpy.AddMessage("Done")
    
except:
    msg = arcpy.GetMessages(2)
    if msg:
        arcpy.AddError(msg)
    sys.exit(1)
