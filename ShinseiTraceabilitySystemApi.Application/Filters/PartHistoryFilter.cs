namespace ShinseiTraceabilitySystemApi.Application.Filters
{
    public class PartHistoryFilter : BaseFilter
    {
        private int area_id = 0;
        private string stk_number = string.Empty;

        public int Area
        {
            get => area_id;
            set => area_id = value;
        }

        public string StkNumber
        {
            get => stk_number;
            set => stk_number = value;
        }
    }
}
