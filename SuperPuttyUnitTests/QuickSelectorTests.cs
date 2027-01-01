using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using System.Windows.Forms;
using SuperPutty.Gui;
using SuperPutty.Data;
using System.Drawing;

namespace SuperPuttyUnitTests
{
    //[TestFixture]
    public class QuickSelectorTests
    {

        [TestView]
        public void Test()
        {
            List<SessionData> sessions = SessionData.LoadSessionsFromFile("c:/Users/beau/SuperPuTTY/sessions.xml");
            QuickSelectorData data = new QuickSelectorData();

            foreach (SessionData sd in sessions)
            {
                data.ItemData.AddItemDataRow(
                    sd.SessionName, 
                    sd.SessionId, 
                    sd.Proto == ConnectionProtocol.Cygterm || sd.Proto == ConnectionProtocol.Mintty ? Color.Blue : Color.Black, null);
            }

            QuickSelectorOptions opt = new QuickSelectorOptions();
            opt.Sort = data.ItemData.DetailColumn.ColumnName;
            opt.BaseText = "Open Session";

            QuickSelector d = new QuickSelector();
            d.ShowDialog(null, data, opt);
        }


    }

    [TestFixture]
    public class QuickSelectorFilterTests
    {
        // run the real filter builder against rows with LIKE special characters
        private static DataView Filter(string text)
        {
            QuickSelectorData data = new QuickSelectorData();
            data.ItemData.AddItemDataRow("O'Brien [prod]", "Prod/O'Brien [prod]", Color.Black, null);
            data.ItemData.AddItemDataRow("50%", "Dev/50%", Color.Black, null);
            data.ItemData.AddItemDataRow("other", "Dev/other", Color.Black, null);

            MethodInfo method = typeof(QuickSelector).GetMethod("FormatFilterString", BindingFlags.NonPublic | BindingFlags.Static);
            string filter = (string)method.Invoke(null, new object[] { text });
            return new DataView(data.ItemData) { RowFilter = filter };
        }

        [Test]
        public void EscapesQuotes()
        {
            DataView view = Filter("O'Brien");
            Assert.AreEqual(1, view.Count);
            Assert.AreEqual("O'Brien [prod]", view[0]["Name"]);
        }

        [Test]
        public void EscapesLikeSpecialCharacters()
        {
            DataView view = Filter("%");
            Assert.AreEqual(1, view.Count);
            Assert.AreEqual("50%", view[0]["Name"]);

            view = Filter("[prod]");
            Assert.AreEqual(1, view.Count);
            Assert.AreEqual("O'Brien [prod]", view[0]["Name"]);
        }
    }
}
