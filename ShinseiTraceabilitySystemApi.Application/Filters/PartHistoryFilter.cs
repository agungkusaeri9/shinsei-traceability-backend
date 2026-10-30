namespace ShinseiTraceabilitySystemApi.Application.Filters
{
    public class PartHistoryFilter : BaseFilter
    {
        private int area_id = 0;
        private int part_batch_id = 0;

        public int Area
        {
            get => area_id;
            set => area_id = value;
        }

        public int PartBatchId
        {
            get => part_batch_id;
            set => part_batch_id = value;
        }

        public int OrderId { get; set; }
    }
}
