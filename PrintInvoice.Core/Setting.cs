using System.Configuration;
using static PrintInvoice.Core.Enums;

namespace PrintInvoice.Core
{
    public class Setting
    {
        // 添加機台編號變更事件
        public static event System.Action<string> MachineNoChanged;

        //測試區or正式區
        private static Enums.Environments _environments = Enums.Environments.Production;
        public static Enums.Environments Environment
        {
            get
            {
                return _environments;
                //return Enums.Environments.Test;//jacktest
            }
            set
            {
                _environments = value;
            }
        }

        private static string _account = "";
        public static string Account
        {
            get
            {
                return _account;
            }
            set
            {
                _account = value;
            }
        }

        private static string _accountName = "";
        public static string AccountName
        {
            get
            {
                return _accountName;
            }
            set
            {
                _accountName = value;
            }
        }

        private static int _ocrExecTimeOut = 20000;
        public static int OcrExecTimeOut
        {
            get
            {
                return _ocrExecTimeOut;
            }
            set
            {
                _ocrExecTimeOut = value;
            }
        }

        private static string _paddleEnvPath = "";
        public static string PaddleEnvPath
        {
            get
            {
                return _paddleEnvPath;
            }
            set
            {
                _paddleEnvPath = value;
            }
        }

        private static string _extractOrderNoByPdf = "N";
        public static string ExtractOrderNoByPdf
        {
            get
            {
                return _extractOrderNoByPdf;
            }
            set
            {
                _extractOrderNoByPdf = value;
            }
        }

        private static string _extractOrderNoByOcr = "N";
        public static string ExtractOrderNoByOcr
        {
            get
            {
                return _extractOrderNoByOcr;
            }
            set
            {
                _extractOrderNoByOcr = value;
            }
        }

        private static AccountTypeEnum _accountType = AccountTypeEnum.User;
        public static AccountTypeEnum AccountType
        {
            get
            {
                return _accountType;
            }
            set
            {
                _accountType = value;
                // 根据账户类型设置对应的名称
                _accountTypeName = _accountType switch
                {
                    AccountTypeEnum.Admin => "管理者帳號",
                    AccountTypeEnum.User => "一般帳號",
                    _ => ""
                };
            }
        }

        private static string _accountTypeName = "";
        public static string AccountTypeName
        {
            get
            {
                return _accountTypeName;
            }
            set
            {
                _accountTypeName = value;
            }
        }

        private static string _machineNo = "";
        public static string MachineNo
        {
            get
            {
                return _machineNo;
            }
            set
            {
                if (_machineNo != value)
                {
                    _machineNo = value;
                    // 觸發機台編號變更事件
                    MachineNoChanged?.Invoke(_machineNo);
                }
            }
        }


        private static string _sellerBan = "24228174";
        private static string _sellerName = "聯合發行股份有限公司";

        public static string SellerBan
        {
            get
            {
                return _sellerBan;
            }
            set
            {
                _sellerBan = value;
            }
        }

        public static string SellerName
        {
            get
            {
                return _sellerName;
            }
            set
            {
                _sellerName = value;
            }
        }

        private static string _invoicePrinter = "";
        public static string InvoicePrinter
        {
            get
            {
                return _invoicePrinter;
            }
            set
            {
                _invoicePrinter = value;
            }
        }

        private static string _shopeeToStoreLabelPrinter = "";
        public static string ShopeeToStoreLabelPrinter
        {
            get
            {
                return _shopeeToStoreLabelPrinter;
            }
            set
            {
                _shopeeToStoreLabelPrinter = value;
            }
        }

        private static string _shopeeToHomeLabelPrinter = "";
        public static string ShopeeToHomeLabelPrinter
        {
            get
            {
                return _shopeeToHomeLabelPrinter;
            }
            set
            {
                _shopeeToHomeLabelPrinter = value;
            }
        }

        private static string _sevenLabelPrinter = "";
        public static string SevenLabelPrinter
        {
            get
            {
                return _sevenLabelPrinter;
            }
            set
            {
                _sevenLabelPrinter = value;
            }
        }

        private static string _familymartLabelPrinter = "";
        public static string FamilyMartLabelPrinter
        {
            get
            {
                return _familymartLabelPrinter;
            }
            set
            {
                _familymartLabelPrinter = value;
            }
        }

        private static string _hilifeLabelPrinter = "";
        public static string HiLifeLabelPrinter
        {
            get
            {
                return _hilifeLabelPrinter;
            }
            set
            {
                _hilifeLabelPrinter = value;
            }
        }

        private static string _invoiceNoFilePath = "";
        public static string InvoiceNoFilePath
        {
            get
            {
                return _invoiceNoFilePath;
            }
            set
            {
                _invoiceNoFilePath = value;
            }
        }

        private static string _invoiceNoFileBackupPath = "";
        public static string InvoiceNoFileBackupPath
        {
            get
            {
                return _invoiceNoFileBackupPath;
            }
            set
            {
                _invoiceNoFileBackupPath = value;
            }
        }

        private static string _logFilePath = "";
        public static string LogFilePath
        {
            get
            {
                return _logFilePath;
            }
            set
            {
                _logFilePath = value;
            }
        }

        private static string _erpFeedbackFilePath = "";
        public static string ErpFeedbackFilePath
        {
            get
            {
                return _erpFeedbackFilePath;
            }
            set
            {
                _erpFeedbackFilePath = value;
            }
        }

        private static string _splitPdfFilePath = "";
        public static string SplitPdfFilePath
        {
            get
            {
                return _splitPdfFilePath;
            }
            set
            {
                _splitPdfFilePath = value;
            }
        }

        private static string _splitPdfSharedFolder = "";
        public static string SplitPdfSharedFolder
        {
            get
            {
                return _splitPdfSharedFolder;
            }
            set
            {
                _splitPdfSharedFolder = value;
            }
        }

        private static string _ftpFilePath = "";
        public static string FtpFilePath
        {
            get
            {
                return _ftpFilePath;
            }
            set
            {
                _ftpFilePath = value;
            }
        }

        private static string _ftpFileBackupPath = "";
        public static string FtpFileBackupPath
        {
            get
            {
                return _ftpFileBackupPath;
            }
            set
            {
                _ftpFileBackupPath = value;
            }
        }

        private static string _ftpType = "";
        public static string FtpType
        {
            get
            {
                return _ftpType;
            }
            set
            {
                _ftpType = value;
            }
        }

        private static string _ftpIP = "";
        public static string FtpIP
        {
            get
            {
                return _ftpIP;
            }
            set
            {
                _ftpIP = value;
            }
        }

        private static string _ftpAccount = "";
        public static string FtpAccount
        {
            get
            {
                return _ftpAccount;
            }
            set
            {
                _ftpAccount = value;
            }
        }

        private static string _ftpPawd = "";
        public static string FtpPawd
        {
            get
            {
                return _ftpPawd;
            }
            set
            {
                _ftpPawd = value;
            }
        }

        private static string _ftpRemotePath = "/Upload";
        public static string FtpRemotePath
        {
            get
            {
                return _ftpRemotePath;
            }
            set
            {
                _ftpRemotePath = value;
            }
        }

        private static int _logRetentionDays = 30;
        public static int LogRetentionDays
        {
            get
            {
                return _logRetentionDays;
            }
            set
            {
                _logRetentionDays = value;
            }
        }

        private static bool _enableLogging = true;
        public static bool EnableLogging
        {
            get
            {
                return _enableLogging;
            }
            set
            {
                _enableLogging = value;
            }
        }

    }
}
