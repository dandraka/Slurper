# Slurper

## BIG NEWS IN VERSION 3.x !
Apart from fixing a few bugs, Slurper 3.x adds JSONL and CSV support. For both of these formats, the files of which can be huge, processing is done using streaming to avoid memory overload.

## Intro
Slurper is an XmlSlurper implementation in .Net, for Xml, Json, JSON Lines and CSV. The idea came from [Groovy's XmlSlurper](http://groovy-lang.org/processing-xml.html) which is hugely useful.

What this does, is convert a file such an xml:

```
<card xmlns="http://businesscard.org">
   <name>John Doe</name>
   <title>CEO, Widget Inc.</title>
   <email>john.doe@widget.com</email>
   <phone>(202) 456-1414</phone>
   <logo url="widget.gif"/>
 </card>
```

or json:

```
{
  "card": {
    "name": "John Doe",
    "title": "CEO, Widget Inc.",
    "email": "john.doe@widget.com",
    "phone": "(202) 456-1414",
    "logo": {
      "url": "widget.gif",
    }
  }
}
```

to a C# object, e.g.

```
card.name
card.title
card.email
card.phone
card.logo.url
```

This is done ***without any need to declare the type***. Behind the scenes it uses a class similar to System.Dynamic.ExpandoObject, named [ToStringExpandoObject](https://gist.github.com/kcuzner/3670e78ae1707a0e959d).

## Downloading:
Under the Release tab you can find the binaries to download, but the ***recommended*** way is to use it as a nuget dependency. The nuget package is named Dandraka.Slurper, here: https://www.nuget.org/packages/Dandraka.Slurper .

## Usage:
The library contains one parser class per format. All of them derive from ```BaseSlurper``` and have the same three methods: ```ParseFile(string path)```, ```ParseText(string text)``` and ```ParseStream(Stream stream)``` (the stream is left open).

| Class | Format |
| --- | --- |
| ```XmlSlurperParser``` | Xml |
| ```JsonSlurperParser``` | Json |
| ```JsonLinesSlurperParser``` | JSON Lines / NDJSON, see [below](#other-formats) |
| ```CsvSlurperParser``` | CSV, TSV and other delimited text, see [below](#other-formats) |

```
var parser = new XmlSlurperParser();
dynamic book = parser.ParseText(xml);
```

The static classes ```XmlSlurper``` and ```JsonSlurper``` of previous versions still work but are obsolete; they just create a parser and use it. To migrate, replace ```XmlSlurper.ParseText(x)``` with ```new XmlSlurperParser().ParseText(x)``` and, for ```JsonSlurper```, with ```new JsonSlurperParser().ParseText(x)```.

### Options
The parsers accept a ```SlurperOptions``` object (```XmlSlurperOptions``` for xml) in the constructor, so different settings can be used at the same time. It has:

* ```ListSuffix```, default ```List```: the suffix of the list properties generated for repeated nodes (see below).
* ```NameSanitizer```, a ```Func<string, string>``` that converts a node name to a property name. By default all characters other than letters and digits are removed, so ```first-name``` becomes ```firstname```.
* ```DtdProcessing``` (xml only), default ```Ignore```: a DOCTYPE is accepted but not processed. Use ```Prohibit``` to reject documents with a DTD or ```Parse``` to expand internal entities. External entities are never resolved.

The (obsolete) static classes have a settable static ```ListSuffix``` property.

### Lists
When encountering arrays or repeated nodes, a property is generated that is named as ```<commonName><ListSuffix>```. For example, parsing the following xml:

```
<?xml version="1.0" encoding="UTF-8"?>
  <Groceries>
    <name>Avocado Dip</name>
    <mfr>Sunnydale</mfr>
    <carb>2</carb>
    <fiber>0</fiber>
    <protein>1</protein>
  </Groceries>
  <Groceries>
    <name>Bagels, New York Style</name>
    <mfr>Thompson</mfr>
    <carb>54</carb>
    <fiber>3</fiber>
    <protein>11</protein>
  </Groceries>
  <Groceries>
    <name>Beef Frankfurter, Quarter Pound</name>
    <mfr>Armitage</mfr>
    <carb>8</carb>
    <fiber>0</fiber>
    <protein>13</protein>
  </Groceries>
```

will return _Bagels, New York Style_ under ```xmlObj.GroceriesList[1].name```.

In a similar way, parsing the following json:

```
{
'Groceries': 
    [
        {
            'name': 'Avocado Dip',
            'mfr': 'Sunnydale',
            'carb': '2',
            'fiber': '0',
            'protein': '1'
        },
        {
            'name': 'Bagels, New York Style',
            'mfr': 'Thompson',
            'carb': '54',
            'fiber': '3',
            'protein': '11'
        },
        {
            'name': 'Beef Frankfurter, Quarter Pound',
            'mfr': 'Armitage',
            'carb': '8',
            'fiber': '0',
            'protein': '13'
        }
    ]
}
```

will return _Bagels, New York Style_ under ```jsonObj.Groceries.GroceriesList[1].name```.

If the value of ```ListSuffix``` is changed to, say, 'Catalogue' (```new JsonSlurperParser(new SlurperOptions { ListSuffix = "Catalogue" })```), the above object with be ```jsonObj.Groceries.GroceriesCatalogue[1].name```.

### Accessing nodes by name and position
Besides dynamic properties, every node can be indexed and enumerated:

```
var catalog = new XmlSlurperParser().ParseText(xml);

catalog["bookList"][0]   // by name; also works for list names, throws KeyNotFoundException if missing
catalog[2]               // by position, throws ArgumentOutOfRangeException if out of range

foreach (var child in catalog)   // all child nodes; elements first, then attributes; list items individually
{
    Console.WriteLine(child);
}
```

A node is an ```IEnumerable<ToStringExpandoObject>```, so with a typed variable (```ToStringExpandoObject```) LINQ works too. A node's text is returned by ```ToString()```, which is null if the node has no text (e.g. it only contains other nodes).

### Values and conversions
All values are text, with implicit conversion to string, bool?, int?, double?, decimal?, bool, int, double and decimal. Numbers are always parsed with the invariant culture (```44.95```, not ```44,95```), regardless of the culture of the machine.

## Examples:
```
using Dandraka.Slurper;

public void PrintXmlContents1()
{
	string xml = "<book id=\"bk101\" isbn=\"123456789\"><author>Gambardella, Matthew</author><title>XML Developer Guide</title></book>";
	var book = new XmlSlurperParser().ParseText(xml);

	// that's it, now we have everything
	Console.WriteLine("id = " + book.id);
	Console.WriteLine("isbn = " + book.isbn);
	Console.WriteLine("author = " + book.author);
	Console.WriteLine("title = " + book.title);
}

public void PrintXmlContents2()
{
	string xml = "<?xml version=\"1.0\" encoding=\"utf-8\" ?>" +
				 "<nutrition>" +
				 "	<food>" +
				 "		<name>Avocado Dip</name>" +
				 "		<mfr>Sunnydale</mfr>" +
				 "		<carb>2</carb>" +
				 "		<fiber>0</fiber>" +
				 "		<protein>1</protein>" +
				 "	</food>" +
				 "	<food>" +
				 "		<name>Bagels, New York Style </name>" +
				 "		<mfr>Thompson</mfr>" +
				 "		<carb>54</carb>" +
				 "		<fiber>3</fiber>" +
				 "		<protein>11</protein>" +
				 "	</food>" +
				 "	<food>" +
				 "		<name>Beef Frankfurter, Quarter Pound </name>" +
				 "		<mfr>Armitage</mfr>" +
				 "		<carb>8</carb>" +
				 "		<fiber>0</fiber>" +
				 "		<protein>13</protein>" +
				 "	</food>" +
				 "</nutrition>";
	var nutrition = new XmlSlurperParser().ParseText(xml);

	// since many food nodes were found, a list was generated and named foodList (common name + "List")
	Console.WriteLine("name1 = " + nutrition.foodList[0].name);
	Console.WriteLine("name2 = " + nutrition.foodList[1].name);
}

public void ReadSettings()
{
	var settings = new XmlSlurperParser().ParseText(getFile("HardwareSettings.xml"));
            
	if (!settings.view.displayIcons)
	{
		DoWhatever();
	}
	    
	int? minFreeSpace = settings.performance.additionalChecks.disk.minFreeSpace;

	// Implicit type conversion works for string, bool?, int?, double?, decimal?, 
	// bool, int, double and decimal.
	// Note that if the xml content cannot be parsed (e.g. you try to use 
	// an xml node as bool but it contains "lalala") then for bool? you get null, 
	// and for bool you get a ValueConversionException.
}
```

```
using Dandraka.Slurper;

public void PrintJsonContents1_Simple()
{
	string json = 
@"{
  'id': 'bk101',
  'isbn': '123456789',
  'author': 'Gambardella, Matthew',
  'title': 'XML Developer Guide'
}".Replace("'", "\"");
	var book = new JsonSlurperParser().ParseText(json);

	// that's it, now we have everything            
	Console.WriteLine("id = " + book.id);
	Console.WriteLine("isbn = " + book.isbn);
	Console.WriteLine("author = " + book.author);
	Console.WriteLine("title = " + book.title);
}

public void PrintJsonContents2_Array()
{
	string json = 
@"{
'Groceries': 
[
	{
		'name': 'Avocado Dip',
		'mfr': 'Sunnydale',
		'carb': '2',
		'fiber': '0',
		'protein': '1'
	},
	{
		'name': 'Bagels, New York Style',
		'mfr': 'Thompson',
		'carb': '54',
		'fiber': '3',
		'protein': '11'
	},
	{
		'name': 'Beef Frankfurter, Quarter Pound',
		'mfr': 'Armitage',
		'carb': '8',
		'fiber': '0',
		'protein': '13'
	}
]
}".Replace("'", "\"");
	var parser = new JsonSlurperParser(new SlurperOptions { ListSuffix = "Inventory" });
	var nutrition = parser.ParseText(json);

	// Since many nodes were found, a list was generated. 
	// It's named common name + "List", so in this case GroceriesList.
	// But note that we've changed the value of ListSuffix to Inventory,
	// so the list name will become GroceriesInventory.
	Console.WriteLine("name1 = " + nutrition.Groceries.GroceriesInventory[0].name);
	Console.WriteLine("name2 = " + nutrition.Groceries.GroceriesInventory[1].name);
}    

public void PrintJsonContents3_TopLevelArray()
{
	string json = 
@"[
	{
		'name': 'Avocado Dip',
		'mfr': 'Sunnydale',
		'carb': '2',
		'fiber': '0',
		'protein': '1'
	},
	{
		'name': 'Bagels, New York Style',
		'mfr': 'Thompson',
		'carb': '54',
		'fiber': '3',
		'protein': '11'
	},
	{
		'name': 'Beef Frankfurter, Quarter Pound',
		'mfr': 'Armitage',
		'carb': '8',
		'fiber': '0',
		'protein': '13'
	}
]".Replace("'", "\"");
	var nutrition = new JsonSlurperParser().ParseText(json);

	// Since many nodes were found, a list was generated and named List. 
	// Normally it's named common name + "List" (e.g. GroceriesList) 
	// but in this case the parent of the array is nameless 
	// (it's the root) ergo just "List".
	Console.WriteLine("name1 = " + nutrition.List[0].name);
	Console.WriteLine("name2 = " + nutrition.List[1].name);
}
```

<a name="other-formats"></a>
## Other formats:

### JSON Lines (NDJSON)

```JsonLinesSlurperParser``` reads one json document per line. Each line is parsed with the same rules as ```JsonSlurperParser```. Blank lines and lines that are not valid json are skipped silently.

```
string jsonl = "{\"name\":\"Avocado Dip\",\"carb\":2}\n{\"name\":\"Bagels\",\"carb\":54}\n";
var nutrition = new JsonLinesSlurperParser().ParseText(jsonl);

Console.WriteLine(nutrition.List[1].name);   // Bagels
int carb = nutrition.List[1].carb;           // 54
```

The lines are in a list named like a top-level json array, i.e. ```List``` (or whatever ```ListSuffix``` is). The list exists even if there is a single line or none.

### CSV / TSV

```CsvSlurperParser``` reads delimited text. The delimiter and the header are given in the constructor:

```
new CsvSlurperParser(char delimiter = ',', bool hasHeader = true, string fieldNamePrefix = "Field", SlurperOptions options = null)
```

```
string csv = "id,title,price\nbk101,XML Guide,44.95\nbk102,Midnight Rain,5.95\n";
var books = new CsvSlurperParser().ParseText(csv);

Console.WriteLine(books.List[1].title);     // Midnight Rain
decimal price = books.List[1].price;        // 5.95

// tab separated
var tsv = new CsvSlurperParser('\t').ParseFile(path);

// no header: columns are named Field1, Field2 etc.
var rows = new CsvSlurperParser(hasHeader: false).ParseText("x,y\nz,w\n");
Console.WriteLine(rows.List[1].Field2);     // w

// no header, custom prefix: Col1, Col2 etc.
var rows2 = new CsvSlurperParser(hasHeader: false, fieldNamePrefix: "Col").ParseText("x,y\n");
```

Details:

* Each row is a node in the ```List``` list (named after ```ListSuffix```), with one property per column. All values are text, with the usual conversions to numbers and booleans. An empty field is an empty string.
* Quoting follows RFC 4180: fields can be enclosed in double quotes, which allows delimiters and line breaks inside the value; a double quote inside is written as two. Line breaks inside quoted fields are returned as ```\n```.
* Header names are trimmed and go through the name sanitizer like all names (```first name``` becomes ```firstname```). Blank header names are replaced by a generated name (```Field2```); duplicate names produce a list (```tagList```).
* Empty lines are skipped. A row with fewer fields than the header only has properties for the fields it has; fields beyond the header get a generated name.
* The delimiter cannot be a double quote or a line break.

### Large files

JSON Lines and CSV can be processed row by row, without loading the file in memory. The ```Enumerate*``` methods return the rows lazily:

```
var parser = new CsvSlurperParser();

foreach (var row in parser.EnumerateFile(path))
{
    Console.WriteLine(row["title"]);
}

await foreach (var row in parser.EnumerateFileAsync(path, cancellationToken))
{
    ...
}
```

Available are ```EnumerateText```, ```EnumerateStream``` and ```EnumerateFile```, plus ```EnumerateStreamAsync``` and ```EnumerateFileAsync``` which return ```IAsyncEnumerable``` and accept a ```CancellationToken```. Files are opened when enumeration starts and streams that you pass are left open. A missing file throws ```FileNotFoundException``` when the method is called. Json and xml are single documents and are always parsed whole.

A VB.Net example:

```
Imports Dandraka.Slurper
Imports System
Imports System.Linq
Imports System.Collections.Generic
Imports System.IO

				
Public Module Module1
	Public Sub Main()
		
		Dim myXml As String = "<Vegetable><name>Avocado Dip</name><mfr>Sunnydale</mfr><nutrient><name>carb</name><value>2</value></nutrient><nutrient><name>fiber</name><value>1</value></nutrient><nutrient><name>protein</name><value>11</value></nutrient></Vegetable>"
		
		Dim myVegetable
		myVegetable = New XmlSlurperParser().ParseText(myXml)
		Console.WriteLine("Vegetable name: " & myVegetable.name.ToString)
		Console.WriteLine("Vegetable manufacturer: " & myVegetable.mfr.ToString)
		Console.WriteLine()
		Dim myNutrientsList As List(Of Dandraka.Slurper.ToStringExpandoObject) = myVegetable.nutrientList
		Dim proteinNutrient As Object = myNutrientsList.FirstOrDefault(Function(i) CType(i, Object).name = "protein")
		Console.WriteLine(proteinNutrient.name.ToString() + " - " + proteinNutrient.value.ToString())
		Console.ReadLine()
	End Sub
End Module
```

## Releases: 
Release 3.0 adds the instance-based parsers (```XmlSlurperParser```, ```JsonSlurperParser```) with per-instance options, ```ParseStream```, node indexers and enumeration, and the ```JsonLinesSlurperParser``` and ```CsvSlurperParser``` with streaming support. The static ```XmlSlurper``` and ```JsonSlurper``` are obsolete but still work. Behavior changes: numbers are parsed with the invariant culture; xml DTDs are ignored by default (see ```DtdProcessing```); strings in json arrays no longer include the quotes; processing instructions in xml no longer cause an error; ```ToString()``` of the root node is now null instead of the type name.

Release 2.0 is renamed, from XmlUtilities to Slurper (since it's more than Xml now, duh 😊). It implements JsonSlurper alongside XmlSlurper and is fully backwards compatible with all previous versions; the only change needed is to change the using clauses, from:

```using Dandraka.XmlUtilities;``` 

to:

```using Dandraka.Slurper;```

## Note: 
Although not required by the license, the author kindly asks that you share any improvements you make.
