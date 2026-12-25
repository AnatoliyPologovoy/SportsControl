using System;

namespace SportsAccounting
{
    /// <summary>Элемент выпадающего списка: отображаемый текст и машинное значение.</summary>
    public class Choice
    {
        public string Text { get; set; }
        public object Value { get; set; }

        public Choice(string text, object value)
        {
            Text = text;
            Value = value;
        }

        public override string ToString()
        {
            return Text;
        }
    }
}
