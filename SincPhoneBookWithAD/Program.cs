using System;
using System.Collections.Generic;
using System.DirectoryServices;
using System.DirectoryServices.AccountManagement;
using System.DirectoryServices.ActiveDirectory;
using System.IO;
using System.Security.AccessControl;
using System.Text;
using System.Text.RegularExpressions;

Directory.CreateDirectory("./phoneBook");
string logName = "phoneBook\\RemotePhonebook.xml";

List<string> GetAdObjects(string objectName, string ouPath)
{

    List<string> ouList = new List<string>();
    using (DirectoryEntry connectToAd = new DirectoryEntry("LDAP://" + ouPath))
    {
        DirectorySearcher searcher = new DirectorySearcher(connectToAd);
        searcher.Filter = "(&(objectClass=" + objectName + "))";
        searcher.SearchScope = SearchScope.Subtree;
        searcher.PropertiesToLoad.Add("distinguishedName");

        var result = searcher.FindAll();
        foreach (SearchResult entry in result)
        {
            ouList.Add(entry.GetDirectoryEntry().Properties["distinguishedName"].Value.ToString());
        }

        result.Dispose();
        searcher.Dispose();
    }

    return ouList;
}

List<string> GetObjectForDataAtridut(string[] objectArray, string atributName, string atributData)
{
    List<string> list = new List<string>();
    for (int i = 0; i < objectArray.Length; i++)
    {
        DirectoryEntry connecrToAD = new DirectoryEntry("LDAP://" + objectArray[i]);
        DirectorySearcher searcher = new DirectorySearcher(connecrToAD);

        searcher.Filter = $"(&({atributName}={atributData}))";
        searcher.PropertiesToLoad.Add("distinguishedName");

        SearchResult result = searcher.FindOne();

        if (result != null)
        {
            list.Add(result.Properties["distinguishedName"][0].ToString());
        }

        list.Add(null);
    }
    return list;
}

List<string> GetAdGroupMember(string groupName, string ouPath)
{
    List <string> list = new List<string>();
    try
    {
        using (DirectoryEntry domainEntry = new DirectoryEntry("LDAP://" + ouPath))
        {
            using (DirectorySearcher searcher = new DirectorySearcher(domainEntry))
            {
                searcher.Filter = $"({groupName})";
                searcher.PropertiesToLoad.Add("member");

                SearchResult result = searcher.FindOne();
                if (result == null)
                {
                    Console.WriteLine($"Группа с {groupName}' не найдена.");
                    Environment.Exit(1);
                }

                var groupEntry = result.GetDirectoryEntry();
                PropertyCollection props = groupEntry.Properties;

                if (props["member"] != null)
                {
                    foreach (string memberDn in props["member"])
                    {
                        using (DirectoryEntry memberEntry = new DirectoryEntry($"LDAP://{memberDn}"))
                        {
                            try
                            {
                                string name = memberEntry.Properties["cn"].Value?.ToString();
                                list.Add(name);
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"Ошибка при получении данных члена: {ex.Message}");
                            }
                        }
                    }
                    return list;
                }
                else
                {
                    Console.WriteLine("В группе нет членов.");
                }
            }
        }
        return list;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Ошибка: {ex.Message}");
    }
    return list;
}

List<string> CutNullData(string[] anyArray)
{
    List<string> cat = new List<string>();
    for (int i = 0; i < anyArray.Length; i++)
    {
        if (anyArray[i] != null)
        {
            cat.Add(anyArray[i].ToString());
        }
    }
    return cat;
}

List<string> SplitStringInList(List<string> inputList, char delimiter, int patOfString = 0)
{
    List<string> result = new List<string>();
    foreach (var item in inputList)
    {
        result.Add(item.Split(delimiter)[patOfString]);
    }
    return result;
}

List<string> FiltrGroupList(List<string> inputList, string filtrValue)
{
    List<string> result = new List<string>();

    foreach (var groupName in inputList)
    {
        if (groupName.Substring(0, filtrValue.Length) == filtrValue)
        {
            result.Add(groupName);
        }
    }

    return result;
}

List<string> SubListFromList (List<string> sourceList, List<string> subtractedList)
{
    List<string> result = new List<string>(sourceList);

    foreach (var groupName in subtractedList)
    {
        result.Remove(groupName);
    }

    return result;
}

string[] GetParametrValue(string configFileLine, char splitChar)
{
    return configFileLine.Split(splitChar);
}

string GetAdUserAtributValue(string attributeName, string userName, string ouPath)
{
    string attributeValue = "";
    using (DirectoryEntry root = new DirectoryEntry($"LDAP://{ouPath}"))
    {
        using (DirectorySearcher searcher = new DirectorySearcher(root))
        {
            searcher.Filter = $"(displayName={userName})";

            searcher.PropertiesToLoad.Add(attributeName);
            searcher.PageSize = 100;

            SearchResultCollection results = searcher.FindAll();
            if (results.Count == 0)
            {

                attributeValue = null;
            }
            else
            {
                SearchResult result = results[0];

                if (result.Properties.Contains(attributeName))
                {
                    attributeValue = result.Properties[attributeName][0].ToString();
                }
                else
                {
                    attributeValue = null;
                }
            }


        }
    }
    return attributeValue;
}

void UsingStreamWriter(string anyString)
{
    using (StreamWriter logWriter = new StreamWriter(logName, true))
    {
        logWriter.WriteLine(anyString);
    }
}

void CreateUnit(List<string> inputList, string ouPath)
{
    foreach (var groupMember in inputList)
    {
        Console.WriteLine(groupMember);
        string telephoneNumber = GetAdUserAtributValue("telephoneNumber", groupMember, ouPath);
        string mobileNumber = GetAdUserAtributValue("mobile", groupMember, ouPath);

        if (CheckUserForDown(groupMember, ouPath) == false)
        {
            if (telephoneNumber != null && mobileNumber != null)
            {
                UsingStreamWriter($"    <Unit Name=\"{groupMember}\" Phone1=\"{telephoneNumber}\" Phone2=\"{mobileNumber}\" />");
            }
            else if (telephoneNumber != null)
            {
                UsingStreamWriter($"    <Unit Name=\"{groupMember}\" Phone1=\"{telephoneNumber}\" />");
            }
        }
        
    }
}

void CreateMenuItem(List<string> inputList, string ouPath, int ident = 1)
{
    string insertingSpaces = "";
    for (int i = 0; i < ident; i++)
    {
        insertingSpaces = insertingSpaces + " ";
    }

    foreach (var groupName in inputList)
    {
        Console.WriteLine(groupName);
        char delimiter = '=';
        UsingStreamWriter($" <Menu Name=\"{insertingSpaces}{groupName.Split(delimiter)[1]}\">");

        List<string> groupMembers = new List<string>();
        groupMembers = GetAdGroupMember(groupName, ouPath);
        groupMembers.Sort();

        CreateUnit(groupMembers, ouPath);

        UsingStreamWriter("</Menu>");
    }
}

bool CheckUserForDown(string userName, string ouPath)
{
    string checkedValue = GetAdUserAtributValue("userAccountControl", userName, ouPath);
    if (checkedValue == "514")
    {
        return true;
    }
    else
    {
        return false;
    }
}

//=============================================================================================================//

using (StreamWriter logWriter = new StreamWriter(logName, false))
{
    logWriter.WriteLine("");
}

string configFilelway = "Config.txt";
List<string> topGroupList = new List<string>();
string ouPath = "";
string destinationPath = "";
using (StreamReader ReaderObject = new StreamReader(configFilelway))
{
    string[] fileData = new string[] { };
    fileData = ReaderObject.ReadToEnd().Split('\n');
    topGroupList = GetParametrValue(fileData[3], ',').ToList();
    ouPath = GetParametrValue(fileData[0], ' ')[1];
    destinationPath = GetParametrValue(fileData[1], ' ')[1];
    destinationPath = destinationPath.TrimEnd();
    ouPath = ouPath.TrimEnd();
}

UsingStreamWriter("<?xml version = \"1.0\" encoding = \"UTF-8\" ?>");
UsingStreamWriter("<YealinkIPPhoneBook>");
UsingStreamWriter("  <Title>Yealink</Title>");

List<string> adGroupsFullName =  new List<string>();
adGroupsFullName = CutNullData(GetObjectForDataAtridut(GetAdObjects("group", ouPath).ToArray(), "info", "dep").ToArray());

List<string> adGroupCn = new List<string>();
adGroupCn = SplitStringInList(adGroupsFullName, ',');


List<string> opNameGroup = new List<string>();
opNameGroup = FiltrGroupList(adGroupCn, "CN=ОП");
adGroupCn = SubListFromList(adGroupCn, opNameGroup);

if (topGroupList[0].TrimEnd() != "")
{
    adGroupCn = SubListFromList(adGroupCn, topGroupList);
    topGroupList.Sort();
    CreateMenuItem(topGroupList, ouPath, 2);
}

adGroupCn.Sort();
CreateMenuItem(adGroupCn, ouPath);
opNameGroup.Sort();
CreateMenuItem(opNameGroup, ouPath, 0);

UsingStreamWriter("</YealinkIPPhoneBook>");

//File.Copy(logName, destinationPath, true);