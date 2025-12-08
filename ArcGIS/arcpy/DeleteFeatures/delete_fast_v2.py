import arcpy
import sys
import time

def main():
    input_fc = arcpy.GetParameterAsText(0)
    where_sql = arcpy.GetParameterAsText(1)
    
    if not input_fc:
        arcpy.AddError("No input")
        return
    
    if not arcpy.Exists(input_fc):
        arcpy.AddError("Input does not exist")
        return
    
    if not where_sql:
        arcpy.AddError("WHERE clause required")
        return
    
    arcpy.AddMessage("Processing...")
    arcpy.AddMessage("Input: " + input_fc)
    if arcpy.Exists(input_fc):
        arcpy.AddMessage("WHERE: " + where_sql)
    
    start_time = time.time()
    
    layer = "lyr"
    arcpy.MakeFeatureLayer_management(input_fc, layer, where_sql)
    
    result = arcpy.GetCount_management(layer)
    count = int(result[0])
    
    if count == 0:
        arcpy.AddMessage("No features found")
        arcpy.Delete_management(layer)
        return
    
    arcpy.AddMessage("Found: " + str(count) + " features")
    arcpy.AddMessage("Deleting...")
    
    arcpy.DeleteFeatures_management(layer)
    
    arcpy.Delete_management(layer)
    
    elapsed = time.time() - start_time
    
    arcpy.AddMessage("Deleted: " + str(count) + " features")
    arcpy.AddMessage("Time: " + str(round(elapsed, 2)) + " seconds")
    
    if elapsed > 0:
        speed = count / elapsed
        arcpy.AddMessage("Speed: " + str(int(speed)) + " features/second")
    
    arcpy.AddMessage("Done!")

try:
    main()
except Exception as error:
    arcpy.AddError(str(error))
    sys.exit(1)

