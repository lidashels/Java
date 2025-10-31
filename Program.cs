using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace PersonDatabaseApp
{
    public class Document
    {
        public int DocType { get; set; }
        public string Series { get; set; }
        public string Number { get; set; }
        public DateTime IssueDate { get; set; }

        public override string ToString()
        {
            string typeName;
            switch (DocType)
            {
                case 1:
                    typeName = "Паспорт";
                    break;
                case 2:
                    typeName = "Свидетельство о рождении";
                    break;
                case 3:
                    typeName = "Загранпаспорт";
                    break;
                default:
                    typeName = "Неизвестно";
                    break;
            }
            return string.Format("{0}: {1} {2}, выдан {3:dd.MM.yyyy}", typeName, Series, Number, IssueDate);
        }
    }

    public class Address
    {
        public string City { get; set; }
        public string Street { get; set; }
        public string House { get; set; }
        public string Building { get; set; }

        public override string ToString()
        {
            string bld = string.IsNullOrEmpty(Building) ? "" : " корп. " + Building;
            return string.Format("{0}, ул. {1}, д. {2}{3}", City, Street, House, bld);
        }
    }

    public class Person
    {
        public int Id { get; set; }
        public string Surname { get; set; }
        public string Name { get; set; }
        public string Patronymic { get; set; }
        public DateTime BirthDate { get; set; }
        public string BirthPlace { get; set; }
        public Address Address { get; set; }
        public Document Document { get; set; }

        public override string ToString()
        {
            return string.Format("{0}. {1} {2} {3}, рожд. {4:dd.MM.yyyy}, место: {5}\nАдрес: {6}\nДокумент: {7}\n",
                Id, Surname, Name, Patronymic, BirthDate, BirthPlace, Address, Document);
        }
    }

    public class DataBase
    {
        //private const string MasterConn = "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True;";
        private const string DbConn = "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=Base;Integrated Security=True;Connect Timeout=30;";

        public DataBase()
        {
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            using (SqlConnection conn = new SqlConnection(DbConn))
            {
                conn.Open();
                string createDb = "IF DB_ID('PersonDB') IS NULL CREATE DATABASE PersonDB;";
                using (SqlCommand cmd = new SqlCommand(createDb, conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }

            using (SqlConnection conn = new SqlConnection(DbConn))
            {
                conn.Open();
                string createTable = @"
                    IF OBJECT_ID('Persons', 'U') IS NULL
                    CREATE TABLE Persons (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        Surname NVARCHAR(50),
                        Name NVARCHAR(50),
                        Patronymic NVARCHAR(50),
                        BirthDate DATE,
                        BirthPlace NVARCHAR(100),
                        City NVARCHAR(50),
                        Street NVARCHAR(50),
                        House NVARCHAR(10),
                        Building NVARCHAR(10),
                        DocType INT,
                        Series NVARCHAR(10),
                        Number NVARCHAR(10),
                        IssueDate DATE
                    );";
                using (SqlCommand cmd = new SqlCommand(createTable, conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // CRUD

        public void Create(Person p)
        {
            using (SqlConnection conn = new SqlConnection(DbConn))
            {
                conn.Open();
                string insert = @"
                INSERT INTO Persons (Surname, Name, Patronymic, BirthDate, BirthPlace,
                                     City, Street, House, Building, DocType, Series, Number, IssueDate)
                VALUES (@Surname, @Name, @Patronymic, @BirthDate, @BirthPlace,
                        @City, @Street, @House, @Building, @DocType, @Series, @Number, @IssueDate)";
                using (SqlCommand cmd = new SqlCommand(insert, conn))
                {
                    cmd.Parameters.AddWithValue("@Surname", p.Surname ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Name", p.Name ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Patronymic", p.Patronymic ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@BirthDate", p.BirthDate);
                    cmd.Parameters.AddWithValue("@BirthPlace", p.BirthPlace ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@City", p.Address != null ? p.Address.City ?? (object)DBNull.Value : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Street", p.Address != null ? p.Address.Street ?? (object)DBNull.Value : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@House", p.Address != null ? p.Address.House ?? (object)DBNull.Value : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Building", p.Address != null && !string.IsNullOrEmpty(p.Address.Building) ? (object)p.Address.Building : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@DocType", p.Document != null ? p.Document.DocType : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Series", p.Document != null ? p.Document.Series ?? (object)DBNull.Value : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Number", p.Document != null ? p.Document.Number ?? (object)DBNull.Value : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@IssueDate", p.Document != null ? (object)p.Document.IssueDate : (object)DBNull.Value);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public List<Person> ReadAll()
        {
            List<Person> list = new List<Person>();
            using (SqlConnection conn = new SqlConnection(DbConn))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("SELECT * FROM Persons", conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        Person p = new Person();
                        p.Id = Convert.ToInt32(reader["Id"]);
                        p.Surname = reader["Surname"].ToString();
                        p.Name = reader["Name"].ToString();
                        p.Patronymic = reader["Patronymic"].ToString();
                        p.BirthDate = Convert.ToDateTime(reader["BirthDate"]);
                        p.BirthPlace = reader["BirthPlace"].ToString();

                        p.Address = new Address
                        {
                            City = reader["City"].ToString(),
                            Street = reader["Street"].ToString(),
                            House = reader["House"].ToString(),
                            Building = reader["Building"].ToString()
                        };

                        p.Document = new Document
                        {
                            DocType = Convert.ToInt32(reader["DocType"]),
                            Series = reader["Series"].ToString(),
                            Number = reader["Number"].ToString(),
                            IssueDate = Convert.ToDateTime(reader["IssueDate"])
                        };

                        list.Add(p);
                    }
                }
            }
            return list;
        }

        public void Update(int id, Person newData)
        {
            using (SqlConnection conn = new SqlConnection(DbConn))
            {
                conn.Open();
                string update = @"
                UPDATE Persons SET
                    Surname=@Surname, Name=@Name, Patronymic=@Patronymic,
                    BirthDate=@BirthDate, BirthPlace=@BirthPlace,
                    City=@City, Street=@Street, House=@House, Building=@Building,
                    DocType=@DocType, Series=@Series, Number=@Number, IssueDate=@IssueDate
                WHERE Id=@Id";
                using (SqlCommand cmd = new SqlCommand(update, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.Parameters.AddWithValue("@Surname", newData.Surname ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Name", newData.Name ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Patronymic", newData.Patronymic ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@BirthDate", newData.BirthDate);
                    cmd.Parameters.AddWithValue("@BirthPlace", newData.BirthPlace ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@City", newData.Address != null ? newData.Address.City ?? (object)DBNull.Value : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Street", newData.Address != null ? newData.Address.Street ?? (object)DBNull.Value : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@House", newData.Address != null ? newData.Address.House ?? (object)DBNull.Value : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Building", newData.Address != null && !string.IsNullOrEmpty(newData.Address.Building) ? (object)newData.Address.Building : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@DocType", newData.Document != null ? newData.Document.DocType : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Series", newData.Document != null ? newData.Document.Series ?? (object)DBNull.Value : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Number", newData.Document != null ? newData.Document.Number ?? (object)DBNull.Value : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@IssueDate", newData.Document != null ? (object)newData.Document.IssueDate : (object)DBNull.Value);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void Delete(int id)
        {
            using (SqlConnection conn = new SqlConnection(DbConn))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("DELETE FROM Persons WHERE Id=@Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // -------------------- ФИЛЬТРАЦИЯ и СОРТИРОВКА --------------------

        public List<Person> FilterByCity(string city)
        {
            List<Person> all = ReadAll();
            return all.Where(p => p.Address.City != null && p.Address.City.Equals(city, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        public List<Person> FilterByBirthRange(DateTime from, DateTime to)
        {
            List<Person> all = ReadAll();
            return all.Where(p => p.BirthDate >= from && p.BirthDate <= to).ToList();
        }

        public List<Person> SortBySurname(bool ascending = true)
        {
            List<Person> all = ReadAll();
            return ascending
                ? all.OrderBy(p => p.Surname).ToList()
                : all.OrderByDescending(p => p.Surname).ToList();
        }

        public List<Person> SortByBirthDate(bool ascending = true)
        {
            List<Person> all = ReadAll();
            return ascending
                ? all.OrderBy(p => p.BirthDate).ToList()
                : all.OrderByDescending(p => p.BirthDate).ToList();
        }
    }

    class Program
    {
        static void Main()
        {
            DataBase db = new DataBase();

            // тестовые данные
            List<Person> initial = GeneratePeople();
            foreach (Person p in initial)
                db.Create(p);

            Console.WriteLine("\nВсе данные:");
            Print(db.ReadAll());

            Console.WriteLine("\nСортировка по фамилии:");
            Print(db.SortBySurname());

            Console.WriteLine("\nСортировка по дате рождения:");
            Print(db.SortByBirthDate(false));

            Console.WriteLine("\nФильтрация по городу: Улан-Удэ");
            Print(db.FilterByCity("Улан-Удэ"));

            Console.WriteLine("\nФильтрация по диапазону дат (1999–2001):");
            Print(db.FilterByBirthRange(new DateTime(1999, 1, 1), new DateTime(2001, 12, 31)));

            SaveToXml("people.xml", db.ReadAll());
            Console.WriteLine("\nXML сохранён как people.xml");
        }

        static void Print(List<Person> list)
        {
            foreach (Person p in list)
                Console.WriteLine(p);
        }

        static List<Person> GeneratePeople()
        {
            List<Person> list = new List<Person>();
            list.Add(new Person
            {
                Surname = "Иванов",
                Name = "Иван",
                Patronymic = "Иванович",
                BirthDate = new DateTime(2000, 3, 15),
                BirthPlace = "Улан-Удэ",
                Address = new Address { City = "Улан-Удэ", Street = "Ленина", House = "10" },
                Document = new Document { DocType = 1, Series = "4010", Number = "123456", IssueDate = new DateTime(2020, 5, 1) }
            });
            list.Add(new Person
            {
                Surname = "Петров",
                Name = "Пётр",
                Patronymic = "Петрович",
                BirthDate = new DateTime(1999, 11, 20),
                BirthPlace = "Иркутск",
                Address = new Address { City = "Иркутск", Street = "Баумана", House = "15" },
                Document = new Document { DocType = 3, Series = "5011", Number = "654321", IssueDate = new DateTime(2021, 3, 10) }
            });
            list.Add(new Person
            {
                Surname = "Сидоров",
                Name = "Сидор",
                Patronymic = "Сидорович",
                BirthDate = new DateTime(1998, 6, 5),
                BirthPlace = "Чита",
                Address = new Address { City = "Чита", Street = "Советская", House = "21" },
                Document = new Document { DocType = 1, Series = "4012", Number = "333444", IssueDate = new DateTime(2019, 1, 1) }
            });
            list.Add(new Person
            {
                Surname = "Николаев",
                Name = "Николай",
                Patronymic = "Андреевич",
                BirthDate = new DateTime(2001, 4, 9),
                BirthPlace = "Бурятия",
                Address = new Address { City = "Улан-Удэ", Street = "Комсомольская", House = "5" },
                Document = new Document { DocType = 2, Series = "1111", Number = "999999", IssueDate = new DateTime(2022, 7, 10) }
            });
            list.Add(new Person
            {
                Surname = "Алексеев",
                Name = "Алексей",
                Patronymic = "Сергеевич",
                BirthDate = new DateTime(2002, 12, 25),
                BirthPlace = "Иркутск",
                Address = new Address { City = "Иркутск", Street = "Пушкина", House = "12" },
                Document = new Document { DocType = 1, Series = "1234", Number = "888777", IssueDate = new DateTime(2020, 11, 11) }
            });
            return list;
        }

        static void SaveToXml(string filename, List<Person> data)
        {
            XmlSerializer serializer = new XmlSerializer(typeof(List<Person>));
            using (FileStream fs = new FileStream(filename, FileMode.Create))
                serializer.Serialize(fs, data);
        }
    }
}
