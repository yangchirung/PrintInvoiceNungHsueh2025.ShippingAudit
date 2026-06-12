using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;

namespace PrintInvoice.BusinessComponent.Services
{

    public class MachineService
    {
        private readonly ShippingAuditContext _context;

        public MachineService()
        {
            _context = new ShippingAuditContext();
        }

        /// <summary>
        /// 依據電腦名稱取得啟用的機器資料 (同步版本)
        /// </summary>
        /// <param name="compterName">可選的機器編號，如果傳入且不在結果中則會加入</param>
        /// <returns>啟用的機器清單</returns>
        public List<Machine> GetEnabledMachineByComputerName(string compterName)
        {
            var machines = _context.Machine
                .Where(m => m.IsEnabled == true && m.ComputerName == compterName)
                .OrderBy(m => m.MachineNo)
                .ToList();

            return machines;
        }

        /// <summary>
        /// 取得所有啟用的機器資料 (同步版本)
        /// </summary>
        /// <param name="machineNo">可選的機器編號，如果傳入且不在結果中則會加入</param>
        /// <returns>啟用的機器清單</returns>
        public List<Machine> GetEnabledMachines(string machineNo = "")
        {
            var machines = _context.Machine
                .Where(m => m.IsEnabled == true && (string.IsNullOrEmpty(m.ComputerName) || m.ComputerName == null))
                .OrderBy(m => m.MachineNo)
                .ToList();

            // 如果傳入的 MachineNo 不為空且不在結果中，則加入該機器
            if (!string.IsNullOrEmpty(machineNo) && !machines.Any(m => m.MachineNo == machineNo))
            {
                var additionalMachine = _context.Machine
                    .Where(m => m.MachineNo == machineNo && m.IsEnabled == true)
                    .FirstOrDefault();
                
                if (additionalMachine != null)
                {
                    machines.Add(additionalMachine);
                    // 重新排序以保持 MachineNo 順序
                    machines = machines.OrderBy(m => m.MachineNo).ToList();
                }
            }

            return machines;
        }

        /// <summary>
        /// 取得所有機器資料 (同步版本)
        /// </summary>
        /// <returns>所有機器清單</returns>
        public List<Machine> GetAllMachines()
        {
            var machines = _context.Machine
                .Where(m => m.IsEnabled == true)
                .OrderBy(m => m.MachineNo)
                .ToList();

            return machines;
        }

        /// <summary>
        /// 更新機器資料
        /// </summary>
        /// <param name="machineNo">機器編號</param>
        /// <param name="invoicePrinter">發票印表機名稱</param>
        /// <param name="shopeeToStoreLabelPrinter">蝦皮店到店標籤印表機名稱</param>
        /// <param name="shopeeToHomeLabelPrinter">蝦皮店到家宅配標籤印表機名稱</param>
        /// <param name="sevenLabelPrinter">統一標籤印表機名稱</param>
        /// /// <param name="familymartLabelPrinter">全家標籤印表機名稱</param>
        /// /// <param name="hilifeLabelPrinter">萊爾富標籤印表機名稱</param>
        /// <param name="computerName">電腦名稱</param>
        /// <param name="updatedBy">更新者</param>
        /// <returns>成功時回傳null，失敗時回傳錯誤訊息</returns>
        public string UpdateMachine(string machineNo, string invoicePrinter, string shopeeToStoreLabelPrinter, string shopeeToHomeLabelPrinter, 
                                    string sevenLabelPrinter, string familymartLabelPrinter, string hilifeLabelPrinter, string computerName, string updatedBy)
        {
            var machines = _context.Machine
                .Where(m => m.MachineNo == machineNo && m.IsEnabled == true)
                .ToList();

            // 檢查是否已經有電腦名稱設定
            foreach (var machine in machines)
            {
                if (!string.IsNullOrEmpty(machine.ComputerName) && machine.ComputerName != computerName)
                {
                    // 此 MachineNo 已經被其他電腦設定，回傳錯誤訊息
                    return $"機器編號 {machineNo} 已經被其他電腦設定，無法重複設定。";
                }
            }

            // 檢查傳入的 computerName 是否已經被其他機器設定過
            var existingMachinesWithComputerName = _context.Machine
                .Where(m => m.ComputerName == computerName && m.MachineNo != machineNo && m.IsEnabled == true)
                .ToList();

            // 如果 computerName 已經被其他機器設定過，先清空那些機器的設定
            foreach (var existingMachine in existingMachinesWithComputerName)
            {
                existingMachine.InvoicePrinter = "";
                existingMachine.ShopeeToStoreLabelPrinter = "";
                existingMachine.ShopeeToHomeLabelPrinter = "";
                existingMachine.SevenLabelPrinter = "";
                existingMachine.FamilyMartLabelPrinter = "";
                existingMachine.HiLifeLabelPrinter = "";
                existingMachine.ComputerName = "";
                existingMachine.UpdatedBy = updatedBy;
                existingMachine.UpdatedTime = DateTime.Now;
            }

            foreach (var machine in machines)
            {
                machine.InvoicePrinter = invoicePrinter;
                machine.ShopeeToStoreLabelPrinter = shopeeToStoreLabelPrinter;
                machine.ShopeeToHomeLabelPrinter = shopeeToHomeLabelPrinter;
                machine.SevenLabelPrinter = sevenLabelPrinter;
                machine.FamilyMartLabelPrinter = familymartLabelPrinter;
                machine.HiLifeLabelPrinter = hilifeLabelPrinter;
                machine.ComputerName = computerName;
                machine.UpdatedBy = updatedBy;
                machine.UpdatedTime = DateTime.Now;
            }

            _context.SaveChanges();
            return "";
        }
    }

}
